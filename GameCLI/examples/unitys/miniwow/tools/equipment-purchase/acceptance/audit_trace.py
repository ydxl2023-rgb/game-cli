"""Audit detached real-frame evidence; never connects to Unity or modifies a save."""
import argparse
import copy
import hashlib
import json
from pathlib import Path


def require(condition, message):
    if not condition:
        raise AssertionError(message)


def economic_projection(frame):
    value = frame["economy"]
    return copy.deepcopy({key: value[key] for key in
                          ("heroId", "heroGold", "heroGoldById", "items", "blacksmith")})


def wallet(state, hero):
    return state["heroGold"] if state["heroId"] == hero else state["heroGoldById"][str(hero)]


def route(frame, hero):
    return (frame.get("actualOwnerFields") or {}).get("routes", {}).get(str(hero))


def order(frame, identity):
    return next((row for row in frame.get("purchases") or [] if row["purchaseId"] == identity), None)


def equipment(state):
    forge = state["blacksmith"]
    rows = forge["shelf"] + list(forge["equipped"].values())
    result = {row["id"]: row["recipeId"] for row in rows}
    require(len(result) == len(rows), "Duplicate equipment instance across shelf/owners.")
    return result


def atomic_trade(before, after, hero, instance, recipe, price):
    """Expect the complete exact-instance trade; compare every captured economic field."""
    require(equipment(before) == equipment(after), "Lost, recreated or duplicated equipment.")
    expected = copy.deepcopy(before)
    forge = expected["blacksmith"]
    item = next((row for row in forge["shelf"] if row["id"] == instance), None)
    require(item is not None and item["recipeId"] == recipe, "Reserved original instance missing.")
    forge["shelf"].remove(item)
    old = forge["equipped"].get(str(hero))
    if old is not None:
        forge["shelf"].append(old)
    forge["equipped"][str(hero)] = item
    forge["sold"][str(recipe)] = forge["sold"].get(str(recipe), 0) + 1
    forge["revenue"] += price
    if expected["heroId"] == hero:
        expected["heroGold"] -= price
    else:
        expected["heroGoldById"][str(hero)] -= price
    # Shelf ordering is presentation-independent; identities remain exact.
    for value in (expected, after):
        value["blacksmith"]["shelf"].sort(key=lambda row: row["id"])
    require(expected == after, "Non-atomic trade, wrong payer/amount, or an unrelated economic mutation.")
    require(wallet(after, hero) == wallet(before, hero) - price, "Wrong personal price.")


def audit(path, hero, instance, recipe, price, outcome, commit_seconds=.5, wait_seconds=2., cleanup=False):
    raw = path.read_bytes()
    records = [json.loads(line) for line in raw.decode("utf-8-sig").splitlines() if line.strip()]
    require(not any(row.get("samplerError") for row in records), "Sampler failed; evidence is incomplete.")
    frames = [row for row in records if row.get("homePresent")]
    require(len(frames) >= 3, "Insufficient actual frame samples.")
    require(all(b["frame"] > a["frame"] and b["gameTime"] >= a["gameTime"]
                for a, b in zip(frames, frames[1:])), "Duplicate, reordered or backwards frames.")
    require(all(row.get("ownerContractRead") and row.get("purchaseContractRead") for row in frames),
            "Missing actual owner or purchase contract.")
    candidates = [(index, purchase) for index, frame in enumerate(frames) for purchase in frame["purchases"]
                  if purchase["heroId"] == hero and purchase["equipmentId"] == instance
                  and purchase["recipeId"] == recipe]
    require(candidates, "No real accepted reservation for requested instance/hero.")
    identity = candidates[0][1]["purchaseId"]
    require(all(row["purchaseId"] == identity for _, row in candidates),
            "Multiple attempts in one segment; split A/B segments with explicit identities.")
    require(all(row["price"] == price for _, row in candidates), "Frozen quote differs from expected source price.")
    first = candidates[0][0]
    require(first > 0 and not frames[first - 1]["purchases"], "Need real pre-reservation baseline.")
    baseline = economic_projection(frames[first - 1])
    require(not candidates[0][1]["committed"], "First sample already committed; missing navigation/timing boundary.")
    changed = [index for index in range(first, len(frames))
               if economic_projection(frames[index]) != baseline]
    arrived = [index for index in range(first, len(frames)) if route(frames[index], hero)
               and route(frames[index], hero).get("purchaseId") == identity
               and route(frames[index], hero).get("arrived")]
    result = {"trace": str(path.resolve()), "sha256": hashlib.sha256(raw).hexdigest(), "hero": hero,
              "equipmentId": instance, "recipeId": recipe, "price": price, "purchaseId": identity,
              "outcome": outcome, "samples": len(frames), "reservationFrame": frames[first]["frame"],
              "scope": "real-frame owner/economy evidence only; provenance, media and full case verdict separate"}
    if outcome == "cancelled":
        require(not changed, "Cancelled reservation changed captured economy.")
        require(order(frames[-1], identity) is None and route(frames[-1], hero) is None,
                "Cancellation has not cleared real order and route.")
    else:
        require(changed and arrived, "No real arrival and committed trade.")
        committed = changed[0]
        current = frames[committed]
        actual_route = route(current, hero)
        require(actual_route and actual_route["purchaseId"] == identity and actual_route["arrived"],
                "Economy changed before actual matching counter arrival.")
        seconds = actual_route["arrivedSeconds"]
        require(isinstance(seconds, (float, int)) and seconds + 1e-6 >= commit_seconds,
                "Economy changed before original arrival delay.")
        require(order(current, identity) and order(current, identity)["committed"],
                "Commit not marked on actual accepted order.")
        earlier = [index for index in arrived if index < committed
                   and route(frames[index], hero)["arrivedSeconds"] < commit_seconds]
        require(earlier, "No observed pre-0.5s arrival window; timing evidence incomplete.")
        require(all(economic_projection(frames[index]) == baseline for index in range(first, committed)),
                "Reservation/walking/wait mutated economy.")
        after = economic_projection(current)
        atomic_trade(baseline, copy.deepcopy(after), hero, instance, recipe, price)
        require(all(economic_projection(frame) == after for frame in frames[committed:]),
                "Late duplicate trade or unrelated mutation; inspect and split scope.")
        # Actual actor evidence is required independently from the route owner's arrival boolean.
        arrival = frames[arrived[0]]
        arrival_route = route(arrival, hero)
        actor = next((row for row in arrival["actors"] if row["actorId"] == arrival_route["actorId"]), None)
        require(actor and actor["phase"] == "Waiting", "Real actor has not stopped at counter.")
        distance2 = sum((a - b) ** 2 for a, b in zip(actor["position"], arrival_route["destination"]))
        require(distance2 < .040001, "Real actor differs from matching route endpoint.")
        require(arrival.get("counterPoints"), "Original Point_60002 observation missing.")
        walking = [frame for frame in frames[first:arrived[0]] if route(frame, hero)
                   and not route(frame, hero)["arrived"]]
        require(walking, "Missing actual walking interval.")
        origins = [row for frame in walking for row in frame["actors"]
                   if row["actorId"] == arrival_route["actorId"]]
        require(any(row.get("route") and row["phase"] != "Waiting"
                    and sum((a - b) ** 2 for a, b in zip(row["position"], actor["position"])) > .0004
                    for row in origins), "No real moving Actor route/position before actual arrival.")
        retired = next((index for index in range(committed + 1, len(frames))
                        if order(frames[index], identity) is None), None)
        require(retired is not None, "Original committed wait has not naturally retired.")
        previous_route = route(frames[retired - 1], hero)
        require(previous_route and previous_route["arrivedSeconds"] + frames[retired]["deltaTime"] + .002
                >= commit_seconds + wait_seconds, "Committed wait retired early; verify actual competing action.")
        result.update({"arrivalFrame": arrival["frame"], "commitFrame": current["frame"],
                       "ownerSecondsAtCommit": seconds, "retiredFrame": frames[retired]["frame"],
                       "personalGoldBefore": wallet(baseline, hero), "personalGoldAfter": wallet(after, hero),
                       "actorId": arrival_route["actorId"], "destination": arrival_route["destination"]})
    if cleanup:
        require(order(frames[-1], identity) is None and route(frames[-1], hero) is None, "Transient action remains.")
        require(frames[-1].get("purchaseViews"), "No actual view cleanup observation.")
        for view in frames[-1]["purchaseViews"]:
            require(str(hero) not in view["fields"]["visuals"] and str(hero) not in view["fields"]["results"],
                    "Actual coin/bubble/result owner remains; wait for natural cleanup.")
    result["assertionsPassed"] = True
    result["productAcceptancePassed"] = False
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--trace", type=Path, required=True)
    parser.add_argument("--hero", type=int, required=True)
    parser.add_argument("--instance", type=int, required=True)
    parser.add_argument("--recipe", type=int, required=True)
    parser.add_argument("--price", type=int, required=True)
    parser.add_argument("--outcome", choices=("success", "cancelled"), required=True)
    parser.add_argument("--require-cleanup", action="store_true")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    require(not args.output.exists(), "Do not overwrite evidence.")
    output = audit(args.trace, args.hero, args.instance, args.recipe, args.price, args.outcome,
                   cleanup=args.require_cleanup)
    args.output.write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(output, ensure_ascii=False))
