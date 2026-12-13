"""One MW-070 batch ledger; offline preparation is the default and never touches Unity.

The frozen-candidate suite supplies actual UI routes and boundary inputs. All matrix
IDs must have executable handlers before starting; missing preparation cannot consume
a round or silently become a skipped product test. Product fixes are never made here.
"""
import argparse
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import sys
import shutil
import traceback
from contextlib import contextmanager
import time
sys.path.append(str(next(path for path in Path(__file__).resolve().parents if (path / "client/Assets").is_dir() and (path / "tools").is_dir()) / "tools/hero-system/completion/acceptance"))
from acceptance_control import ControlFile, RequestedStop

HERE = Path(__file__).resolve().parent
ROOT = next(path for path in HERE.parents if (path / "client/Assets").is_dir() and (path / "tools").is_dir())


class EvidenceIncomplete(Exception):
    """A dependent case is blocked; preserve the concrete reason without passing it."""


class ToolFailure(Exception):
    """Transport or observation failure, distinct from product assertions."""


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def retained_results(path):
    """Accept the signed reviewed55 ledger while preserving its raw reuse/provenance."""
    data = json.loads(Path(path).read_bytes())
    if isinstance(data.get("cases"), list):
        assert data.get("round") in (4, 5, 6) and (data.get("originalRawRecordsUnmodified") or data.get("rawRecordsUnmodified"))
        return {row["id"]: {**row, "status": row["reviewedStatus"]} for row in data["cases"]}
    return data.get("results", data)


def retained_candidate(path):
    data = json.loads(Path(path).read_bytes())
    if isinstance(data.get("candidate"), dict):
        return data["candidate"]
    return json.loads((Path(path).parent / "candidate-before.json").read_bytes())


def validate_final_scope(args):
    previous = retained_results(args.reuse_results)
    identities = {row["id"] for row in matrix()}
    assert set(previous) == identities, "Reviewed prior ledger must identify all55 cases"
    selected = set(args.cases) | {"Q07"}
    assert selected <= identities and len(selected) < 55
    must_repeat = {identity for identity, result in previous.items()
                   if result["status"] not in ("passed", "reused")}
    assert must_repeat <= selected, {"failedOrIncompleteMustRepeat": sorted(must_repeat - selected)}
    checkpoint = json.loads(args.reuse_checkpoints.read_bytes())
    candidate = retained_candidate(args.reuse_results)
    assert checkpoint["candidateSha256"] == candidate["sha256"]
    assert digest(Path(candidate["path"])) == candidate["sha256"]
    assert checkpoint["reviewedResultsSha256"] == digest(args.reuse_results)
    import natural_resume
    kept = checkpoint["kept"]
    if getattr(args, 'round', 5) == 6:
        assert args.remaining_authorization and args.control_file and args.media_prerequisite
        prerequisite = json.loads(args.media_prerequisite.read_bytes())
        assert prerequisite['passed'] and prerequisite['actualPlaybackVisible']
        assert prerequisite['candidateSha256'] == digest(args.manifest)
        for key in ('manifest', 'video'):
            evidence = prerequisite[key]
            assert digest(ROOT / evidence['path']) == evidence['sha256']
        assert prerequisite['video']['status'] == 'closed' and prerequisite['video']['decodeExit'] == prerequisite['video']['captureExit'] == 0
        path = Path(kept['natural-final'])
        assert digest(path) == checkpoint['naturalFinalSha256']
        saved = json.loads(json.loads(path.read_bytes())['home.homeentity.village'])
        sources = {key: row for key, row in saved['heroExperienceReceipts'].items() if row['heroId'] == 129}
        assert saved['growth']['129'] == {'star': 1, 'level': 2, 'exp': 840}
        assert len(sources) == len(kept['naturalHunts']) == 14
        assert all(kept['naturalHunts'][key]['receipt'] == row for key, row in sources.items())
    else:
        natural_resume.validate_resume(Path(kept["natural-resume"]), Path(kept["natural-resume-provenance"]), kept["naturalHunts"])
    return previous, selected


def matrix():
    text = (HERE / "MATRIX.md").read_text(encoding="utf-8")
    rows = []
    for line in text.splitlines():
        match = re.match(r"^\|([RTELBQ]\d{2})\|([^|]+)\|([^|]+)\|$", line)
        if match:
            identity, trigger, expected = match.groups()
            rows.append({"id": identity, "group": "RTELBQ".index(identity[0]) + 1,
                         "trigger": trigger, "expected": expected, "status": "not-run"})
    assert len(rows) == 55 and len({row["id"] for row in rows}) == 55
    return rows


def preparation():
    suite = load_suite(HERE / "suite.py")
    suite.validate()
    current_tools = HERE / "CURRENT-TOOLS.json"
    compiled = json.loads(current_tools.read_bytes()).get("observer") if current_tools.is_file() else None
    if compiled:
        verify_observer(Path(compiled["dll"]))
    return {"task": "MW-070", "candidateFrozen": False, "unityTouched": False,
            "roundStarted": False, "roundNames": ["补齐第1轮 / 英雄总第4轮", "补齐第2轮 / 英雄总第5轮"],
            "matrixSha256": digest(HERE / "MATRIX.md"), "cases": matrix(),
            "oracles": {path.name: digest(path) for path in [HERE / "ledger.py", HERE / "CompletionReviewObserver.cs"]},
            "runtimeReady": True, "observerCompiled": bool(compiled), "observer": compiled,
            "remainingPreparation": "Frozen candidate, fresh protection and sole Unity lease pending; independent runtime/media/conventions not signed."}


def verify_observer(dll):
    """Reject stale independent tooling before the protected Unity session starts."""
    record_path = dll.parent / "compile.json"
    record = json.loads(record_path.read_bytes())
    assert record["exit"] == 0 and digest(dll) == record["sha256"], "Observer binary differs from its compiler evidence"
    for relative, source in record["sources"].items():
        assert digest(ROOT / relative) == source["original"], "Observer source drift: " + relative
        assert digest(dll.parent / Path(relative).name) == source["compiled"], "Compiled observer source drift: " + relative
    for reference, expected in record["references"].items():
        assert digest(ROOT / reference) == expected, "Current compiler reference drift: " + reference
    return {"dll": str(dll), "sha256": digest(dll), "compile": str(record_path), "compileSha256": digest(record_path)}


def load_suite(path):
    sys.path.insert(0, str(HERE))
    spec = importlib.util.spec_from_file_location("mw070_frozen_suite", path)
    suite = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(suite)
    handlers = suite.CASES
    expected = {row["id"] for row in matrix()}
    assert set(handlers) == expected, {"missing": sorted(expected - set(handlers)), "unexpected": sorted(set(handlers) - expected)}
    assert all(callable(value) for value in handlers.values())
    if hasattr(suite, "validate"):
        suite.validate()
    return suite


def execute(args, suite):
    observer_evidence = verify_observer(args.observer)
    # These imports are deliberately unavailable to offline preparation.
    sys.path.insert(0, str(ROOT / "tools/hero-system/acceptance"))
    from preflight import run
    from s2_runner import check_manifest
    # Historical Session imports change sys.path and may cache an unrelated compiler module.
    compiler_spec = importlib.util.spec_from_file_location("compile_observer", ROOT / "tools/hero-system/acceptance/compile_observer.py")
    retained_compiler = importlib.util.module_from_spec(compiler_spec)
    compiler_spec.loader.exec_module(retained_compiler)
    sys.modules["compile_observer"] = retained_compiler
    spec = importlib.util.spec_from_file_location("mw069_unchanged_route_helpers", ROOT / "tools/hero-system/acceptance/run_batch.py")
    retained = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(retained)

    class CompletionReview(retained.Batch):
        def check_control(self):
            if getattr(self, 'control_stop_raised', False):
                return
            if not hasattr(self, 'controls'):
                self.controls = ControlFile(args.control_file, digest(args.manifest))
            try:
                reason = self.controls.stop_reason()
            except Exception as error:
                reason = 'Invalid candidate-bound control file; normal safe stop: ' + str(error)
            if reason:
                self.control_stop_raised = True
                self.save('normal-stop-request', {'reason': reason, 'controlFile': str(args.control_file),
                    'currentCase': getattr(self, 'current_case', None), 'utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
                    'normalContextUnwind': True, 'processKillUsed': False})
                raise RequestedStop(reason)

        def wait(self, predicate, description, timeout=60):
            def guarded():
                self.check_control()
                return predicate()
            return super().wait(guarded, description, timeout)

        def await_native_media(self, label):
            manifest = self.output / (label + '-manifest.json')
            started = time.monotonic()
            self.save(label + '-pending-independent-media', {'status': 'pending', 'manifest': str(manifest),
                'sha256': digest(manifest), 'candidateSha256': digest(args.manifest), 'controlFile': str(args.control_file)})
            while time.monotonic() - started < args.media_gate_seconds:
                self.check_control()
                try:
                    status = self.controls.clip(label, manifest)
                except Exception as error:
                    self.save(label + '-invalid-media-signal', {'reason': str(error), 'notProductFailure': True})
                    return 'invalid'
                if status != 'pending':
                    self.save(label + '-independent-media-gate', {'status': status, 'manifestSha256': digest(manifest),
                        'controlFile': str(args.control_file), 'controlFileSha256': digest(args.control_file)})
                    return status
                time.sleep(.3)
            return 'pending'

        def case_media_status(self, identity):
            clips = self.required_media_clips.get(identity, [])
            if not clips:
                return 'pending'
            statuses = [self.controls.clip(label, self.output / (label + '-manifest.json')) for label in clips]
            return 'failed' if 'failed' in statuses else 'passed' if all(status == 'passed' for status in statuses) else 'pending'

        def shared_native_block(self, label):
            return bool(self.controls.read().get('clips', {}).get(label, {}).get('sharedNativeBlock'))

        def parsed(self, member, *values):
            if member == "Navigation" and values == (60018,):
                return json.loads(self.call("CompletionReviewObserver", "Navigation", *values))
            return super().parsed(member, *values)

        @contextmanager
        def video(self, label, resize=False):
            assert not getattr(self, "active_capture", None), "Nested recorders are not allowed"
            capture = {"label": label, "resize": resize, "part": 0, "segments": [label]}
            capture["manager"] = super().video(label, resize=resize)
            capture["manager"].__enter__()
            self.active_capture = capture
            try:
                yield
            finally:
                current = self.active_capture
                self.active_capture = None
                if current and current.get("manager"):
                    current["manager"].__exit__(None, None, None)
                self.required_media_clips.setdefault(getattr(self, 'current_case', 'unknown'), []).extend(capture['segments'])
                self.save(label + "-restart-segments", {"segments": capture["segments"],
                    "domainTransitionsRecorded": False, "originalBackendAndGuardUnchanged": True})

        def full_restart(self):
            capture = getattr(self, "active_capture", None)
            if capture:
                capture["manager"].__exit__(None, None, None)
                capture["manager"] = None
            super().full_restart()
            if capture:
                capture["part"] += 1
                label = capture["label"] + "-after-restart-" + str(capture["part"])
                capture["segments"].append(label)
                capture["manager"] = super().video(label, resize=capture["resize"])
                capture["manager"].__enter__()

        def complete(self):
            self.results = {}
            self.controls = ControlFile(args.control_file, digest(args.manifest))
            self.required_media_clips = {}
            self.control_stop_raised = False
            tool_folder = self.output / "independent-tool-sources"
            tool_folder.mkdir(exist_ok=False)
            tool_sources = {}
            for source in sorted(HERE.iterdir()):
                if source.suffix in (".py", ".cs"):
                    shutil.copyfile(source, tool_folder / source.name)
                    tool_sources[source.name] = digest(source)
            self.save("independent-tool-source-hashes", tool_sources)
            self.save("candidate-before", check_manifest(args.manifest))
            self.save("round-continuation" if args.resume_results else "round-start", {"round": args.round, "task": "MW-070",
                "name": {4: "补齐第1轮 / 英雄总第4轮", 5: "补齐第2轮 / 英雄总第5轮", 6: "用户追加剩余范围 / 英雄总第6轮"}[args.round],
                "userAdditionalAuthorization": args.remaining_authorization,
                "suite": str(args.suite), "suiteSha256": digest(args.suite),
                "matrixSha256": digest(HERE / "MATRIX.md"),
                "observer": observer_evidence,
                "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "continuationOf": str(args.resume_results) if args.resume_results else None,
                "continuationSourceSha256": digest(args.resume_results) if args.resume_results else None,
                "continuationReason": args.resume_reason, "sameFrozenCandidate": bool(args.resume_results)})
            self.load_observer()
            rows = matrix()
            selected = {row["id"] for row in rows}
            if args.resume_results:
                previous = json.loads(args.resume_results.read_bytes())
                selected = set(args.resume_cases) | ({row["id"] for row in rows} - set(previous)) | {"Q07"}
                # Resolve the opaque original native-report exception first; unrelated groups still follow.
                if "B08" in selected:
                    rows.sort(key=lambda row: row["id"] != "B08")
                self.save("tool-continuation-scope", {"selected": sorted(selected),
                    "priorResults": str(args.resume_results), "priorResultsSha256": digest(args.resume_results),
                    "priorCheckpoints": str(args.resume_checkpoints), "priorCheckpointsSha256": digest(args.resume_checkpoints),
                    "reason": args.resume_reason, "productChanged": False, "round": 4})
            if args.round in (5, 6):
                previous, selected = validate_final_scope(args)
                self.save("round" + str(args.round) + "-scope-and-reuse", {"selected": sorted(selected),
                    "previousResults": str(args.reuse_results), "previousResultsSha256": digest(args.reuse_results),
                    "previousCheckpoints": str(args.reuse_checkpoints), "previousCheckpointsSha256": digest(args.reuse_checkpoints),
                    "impactBasis": args.impact_note, "full55Repeated": False})
            for index, row in enumerate(rows):
                identity = row["id"]
                if identity not in selected:
                    source_path = args.resume_results or args.reuse_results
                    old_status = previous[identity]["status"]
                    self.results[identity] = {**row, "status": "reused" if old_status in ("passed", "reused") else old_status,
                        "sourceResult": previous[identity], "sourceResults": str(source_path), "sourceSha256": digest(source_path),
                        "basis": args.resume_reason or args.impact_note}
                    self.save("case-results", self.results)
                    continue
                self.current_case = identity
                if args.round != 6 and not getattr(self, "business_entered", False) and identity != "R01":
                    if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true":
                        self.call("MiniwowSessionProbe", "ClickStart")
                        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                            "normal Home before resumed handlers", 45)
                    self.business_entered = True
                self.issues = []
                result = {**row, "status": "in-progress"}
                self.results[identity] = result
                self.save("case-results", self.results)
                try:
                    self.check_control()
                    evidence = suite.CASES[identity](self)
                    assert isinstance(evidence, dict) and evidence.get("evidence"), "A passing case must cite raw evidence."
                    if args.round == 6 and identity in {'B03','B08','B09','B10','B11','B12','Q05'}:
                        media = self.case_media_status(identity)
                        result.update(evidence, functionStatus='passed', status='passed' if media == 'passed' else 'failed' if media == 'failed' else 'pending-media', mediaStatus=media)
                    else:
                        result.update(evidence, status="passed", mediaStatus="pending-independent-review")
                except RequestedStop as error:
                    result.update(status='incomplete', category='normal-stop-request', reason=str(error))
                except Exception as error:
                    if type(error).__name__ == 'SubcaseFailures':
                        result.update(status='failed' if any(row['functionStatus']=='failed' for row in error.results) else 'incomplete',
                                      category='independent-subcase-results', subcases=error.results, reason=str(error))
                    elif type(error).__name__ == "EvidenceIncomplete":
                        result.update(status="incomplete", category="evidence-gap", reason=str(error))
                        if identity == 'Q06':
                            result.update(mediaStatus=getattr(self, 'media_summary', {}).get('status', 'pending'), category='independent-media')
                    elif type(error).__name__ == "ToolFailure":
                        result.update(status="incomplete", category="tool-failure", reason=str(error), traceback=traceback.format_exc())
                    else:
                        result.update(status="failed", category="product-or-assertion-review", reason=str(error), traceback=traceback.format_exc())
                finally:
                    self.save("case-results", self.results)
                    if hasattr(suite, "save_checkpoints"):
                        suite.save_checkpoints(self)
                if self.control_stop_raised:
                    for pending in rows[index + 1:]:
                        key = pending['id']
                        self.results[key] = ({**pending, 'status': 'incomplete', 'category': 'not-run-after-normal-stop'}
                            if key in selected else {**pending, 'status': 'reused', 'sourceResult': previous[key],
                                'sourceResults': str(args.reuse_results), 'sourceSha256': digest(args.reuse_results)})
                    self.save('case-results', self.results)
                    break
                # A drift or protection failure must never be hidden by ordinary case continuation.
                if index == len(rows) - 1 or rows[index + 1]["group"] != row["group"]:
                    self.save("candidate-after-group-" + str(row["group"]) + "-" + identity, check_manifest(args.manifest))
                if hasattr(suite, "after_case"):
                    try:
                        suite.after_case(self, identity, result)
                    except Exception:
                        self.save(identity + "-cleanup-tool-failure", {"traceback": traceback.format_exc()})
                        try:
                            suite.recover_after_case(self, identity)
                        except Exception:
                            self.save(identity + '-bounded-recovery-failed-safe-stop', {'traceback': traceback.format_exc(),
                                'noSecondInvalidInputReload': True})
                            self.control_stop_raised = True
                            raise RequestedStop('Verified temporary-input recovery failed; original user restoration only')
            self.save("candidate-after", check_manifest(args.manifest))
            for identity, result in self.results.items():
                if result.get('status') == 'pending-media':
                    media = self.case_media_status(identity)
                    result.update(mediaStatus=media)
                    if media in ('passed','failed'):result['status']=media
            self.save('case-results', self.results)
            self.save("batch-summary", {"results": self.results, "signed": False,
                "function": "pending-independent-review", "uiDynamic": "pending-independent-media-review",
                "conventions": "pending-independent-review", "ordinaryFailuresDidNotStopUnrelatedCases": True})

    live = {}
    def complete(review):
        live["review"] = review
        review.complete()
    run(args, CompletionReview, complete)
    review = live["review"]
    from preflight import verify_original
    verify_original(args.protection)
    editor = json.loads((review.output / "final-editor.json").read_bytes())
    assert not any(editor[key] for key in ("isPlaying", "isPlayingOrWillChangePlaymode", "isPaused"))
    final = {"latestProtection": str(args.protection), "typedAndCompleteNamespaceMirrorsExact": True,
             "editor": editor, "activeBackup": False, "candidate": check_manifest(args.manifest)}
    review.save("Q07-actual-post-restore", final)
    review.results["Q07"].update(status="passed", evidence=["Q07-actual-post-restore.json", "final-console.json"])
    review.save("case-results", review.results)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prepare", type=Path, help="Write the not-run matrix; does not contact Unity.")
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--lease-received", action="store_true")
    parser.add_argument("--round", type=int, choices=(4, 5, 6))
    parser.add_argument("--manifest", type=Path)
    parser.add_argument("--observer", type=Path)
    parser.add_argument("--protection", type=Path)
    parser.add_argument("--suite", type=Path, default=HERE / "suite.py")
    parser.add_argument("--delivery-index", type=Path)
    parser.add_argument("--conventions-review", type=Path)
    parser.add_argument("--media-review", type=Path)
    parser.add_argument("--cases", nargs="+", help="Round5 failed/affected matrix IDs only; Q07 always runs.")
    parser.add_argument("--reuse-results", type=Path)
    parser.add_argument("--reuse-checkpoints", type=Path)
    parser.add_argument("--impact-note")
    parser.add_argument('--remaining-authorization', help='Explicit user追加授权; round6 only, original4/5 remain closed.')
    parser.add_argument('--control-file', type=Path, help='Atomic JSON normal-stop/media signal file, bound to this candidate.')
    parser.add_argument('--media-prerequisite', type=Path, help='Independent actual-visible short-chain prerequisite, not a case acceptance pass.')
    parser.add_argument('--media-gate-seconds', type=int, default=600)
    parser.add_argument("--resume-results", type=Path)
    parser.add_argument("--resume-checkpoints", type=Path)
    parser.add_argument("--resume-cases", nargs="+")
    parser.add_argument("--resume-reason")
    args = parser.parse_args()
    if not args.execute:
        plan = preparation()
        if args.prepare:
            args.prepare.write_text(json.dumps(plan, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"matrixCases": len(plan["cases"]), "roundStarted": False, "unityTouched": False,
                          "runtimeReady": plan["runtimeReady"], "observerCompiled": plan["observerCompiled"]}, ensure_ascii=False))
    else:
        assert args.lease_received and args.round and all((args.manifest, args.observer, args.protection, args.suite))
        if args.round == 4:
            assert not args.cases and not args.reuse_results, "Round4 must execute the complete55 matrix once."
            if args.resume_results:
                assert args.resume_checkpoints and args.resume_cases and args.resume_reason
                assert set(args.resume_cases) <= {row["id"] for row in matrix()}
                old_candidate = json.loads((args.resume_results.parent / "candidate-before.json").read_bytes())
                assert digest(args.manifest) == old_candidate["sha256"], "Tool continuation requires the identical frozen candidate"
                assert json.loads(args.resume_checkpoints.read_bytes())["candidateSha256"] == old_candidate["sha256"]
        else:
            assert args.cases and args.reuse_results and args.reuse_checkpoints and args.impact_note
            validate_final_scope(args)  # Pure reads before any protected session/Play or round-start.
        suite = load_suite(args.suite)  # Fail missing handlers BEFORE Play or a round-start record.
        args.mode = "hero-completion-batch"
        execute(args, suite)
