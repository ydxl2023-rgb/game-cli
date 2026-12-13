"""Independent fixture plumbing; imports no Unity client and does not install a save.

Every input is an explicit frozen JSON plus declared differences. Each operation calls
the actual production method on that detached copy and asserts live state is unchanged.
These samples cannot certify natural ownership, resource acquisition or hunting income.
"""
import hashlib
import json
from pathlib import Path


class Detached:
    def __init__(self, review, path, label, declared_fields=(), origin=None):
        self.review = review
        self.path = Path(path).resolve(strict=True)
        self.label = label
        self.index = 0
        supplied = json.loads(self.path.read_bytes())
        self.envelope = supplied if isinstance(supplied.get("home.homeentity.village"), str) else None
        self.provenance = {"path": str(self.path), "sha256": hashlib.sha256(self.path.read_bytes()).hexdigest(),
            "declaredFields": list(declared_fields), "origin": origin or str(self.path),
            "natural": False, "changesSystemClock": False, "installsUserPreferences": False,
            "seedSelectionOrRetries": False}
        review.save(label + "-fixture-provenance", self.provenance)

    def invoke(self, method, *args):
        self.index += 1
        value = json.loads(self.review.call("CompletionReviewObserver", method, str(self.path), *args))
        assert value["detached"] and value["liveUnchanged"], "Detached test changed the live aggregate"
        name = f"{self.label}-{self.index:03}-{method}"
        self.review.save(name, value)
        next_path = self.review.output / (name + "-next-input.json")
        if self.envelope is not None:
            self.envelope["home.homeentity.village"] = json.dumps(value["after"], ensure_ascii=False)
        next_path.write_text(json.dumps(self.envelope or value["after"], ensure_ascii=False, indent=2), encoding="utf-8")
        self.path = next_path
        return value, name + ".json"

    def recruit(self, operation, now=0, receipt="", value=1, diamond=False):
        return self.invoke("RecruitOperation", operation, now, receipt, value, diamond)

    def experience(self, hero, receipt, amount):
        return self.invoke("ExperienceBoundary", hero, receipt, str(amount)) if abs(amount) > 9007199254740991 \
            else self.invoke("ExperienceOperation", hero, receipt, amount)


def actual_link(review, href=None):
    """Click a real current linked glyph only after observing raycast ownership."""
    projection = json.loads(review.call("CompletionReviewObserver", "Links"))
    name = "links-" + str(projection["frame"])
    review.save(name, projection)
    targets = [row for row in projection["rows"] if row["hit"] and row["ownsRaycast"]
               and (href is None or row["href"] == href)]
    assert targets, {"missingVisibleLink": href, "projection": projection}
    target = targets[0]
    pointer = json.loads(review.call("CompletionReviewObserver", "ClickText", target["instance"],
                                    target["point"]["x"], target["point"]["y"]))
    review.save(name + "-pointer", pointer)
    assert pointer["accepted"]
    return target, [name + ".json", name + "-pointer.json"]
