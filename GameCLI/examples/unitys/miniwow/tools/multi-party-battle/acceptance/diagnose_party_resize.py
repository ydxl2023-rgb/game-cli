"""Explicit independent resize settling diagnostic; no pointer bypass or product repair."""
from pathlib import Path
from types import SimpleNamespace
import json
import time
import traceback
from run_party_review import PartySession
from s2_runner import check_manifest, ROOT

args = SimpleNamespace(mode="resize-settle-diagnostic", protection=ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/protection.json",
    observer=ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/observer-party-01/PartyIndependentReview.dll",
    input=ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01/fixture-preferences-before-restore.json",
    input_kind="natural-checkpoint", input_origin="retained MW026 natural60321 exact bytes")
manifest = ROOT / "client/Library/GameCLI/MultiPartyBattle/s4-party-candidate-01/manifest.json"
s = PartySession(args)
print(s.output, flush=True)
try:
    s.save("candidate-before", check_manifest(manifest))
    s.start()
    s.install_exact_input()
    s.open_deployment()
    s.capture("initial-1920")
    s.deployment("initial-1920")
    for height, safe in [(1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
        s.call("MiniwowHomeProbe", "SetResolution", 1080, height)
        s.call("EquipmentReviewObserver", "ApplySafeArea", safe)
        time.sleep(.6)
        s.deployment(str(height) + "-" + str(safe))
        s.click("CloseClick")
        s.open_deployment()
    s.call("EquipmentReviewObserver", "ApplySafeArea", False)
    s.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
    for delay in [0, .5, 2, 5]:
        if delay:
            time.sleep(delay)
        s.deployment("reset1920-after-" + str(delay))
        s.capture("reset1920-after-" + str(delay))
    delivered = s.parsed("ClickDeploymentHero", 139)
    s.save("after-settling-real-pointer", delivered)
    s.deployment("after-settling-pointer-state")
    s.save("diagnostic-result", {"pointerAcceptedAfterSettling": delivered["pointer"]["accepted"],
        "scope": "No business event or raycast bypass; explicit all-source resizing and >7.5 seconds settling"})
except Exception:
    s.save("failure", {"traceback": traceback.format_exc()})
    raise
finally:
    s.finish()
    s.save("console-after-stop", s.cli("console", "--type", "error", "--count", "80"))
    s.save("candidate-after", check_manifest(manifest))
    s.save("s0-user-restored", __import__("protect").verify(s.original_protection))
