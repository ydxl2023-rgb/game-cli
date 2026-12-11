"""Scoped native CustomEditor side-effect review at Login; no Computer Use or economic input."""
import json
from run_growth import GrowthReview, main


class InspectorReview(GrowthReview):
    def chain(self):
        assert self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true"
        assert not json.loads(self.call("MiniwowRuntimeProbe", "Snapshot"))["instances"]
        before = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save("actual-user-typed-before-native-GUI", before)
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.inspector_observer.resolve(strict=True)))
        target = self.output / "actual-native-CustomEditor-Layout-Repaint.json"
        request = json.loads(self.call("GrowthInspectorReview", "Begin", str(target)))
        self.save("native-GUI-request", request)
        assert request["accepted"], request

        def complete():
            value = json.loads(self.call("GrowthInspectorReview", "Status"))
            return value if value["complete"] else None

        result = self.wait(complete, "actual native CustomEditor Layout/Repaint and cleanup", 200)
        self.save("actual-native-GUI-result-with-window-cleanup", result)
        assert result["passed"] and result["selectionRestored"] and result["editorPrefsRestored"]
        assert result["prefabContentsUnloaded"] and result["nativeWindowsRemaining"] == 0
        assert result["records"] and all(row["actualOnInspectorGuiInvoked"] and row["unchanged"]
            and row["layouts"] > 0 and row["repaints"] > 0 for row in result["records"])
        after = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save("actual-user-typed-after-native-GUI", after)
        assert before == after
        assert not json.loads(self.call("MiniwowRuntimeProbe", "Snapshot"))["instances"]
        self.console("native-CustomEditor-original-Play-console")
        self.save("native-CustomEditor-scoped-result", {"normalLoginOnly": True,
            "actualRegisteredCustomEditorLayoutAndRepaint": True,
            "realFormalPrefabContentsPreviewUnloadedWithoutSaving": True,
            "originalAndDeclaredStaleHashCases": len(result["records"]),
            "bindingsSelectionEditorPrefsAndTypedPreferencesUnchanged": True,
            "nativeInspectorVisuallyWatched": False, "computerUse": False,
            "runtimeVisualAcceptanceIsSeparate": True, "productAcceptancePassed": False})


if __name__ == "__main__":
    main(InspectorReview, "native-inspector")
