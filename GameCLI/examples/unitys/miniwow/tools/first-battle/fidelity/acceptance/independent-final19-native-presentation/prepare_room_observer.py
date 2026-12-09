"""Create external final19 observation source, without importing/compiling into Unity."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
source = (HERE.parent / "independent-final18-speed-authoring/IndependentRoomFlow17.cs").read_text(encoding="utf8")
source = source.replace("IndependentRoomFlow17", "IndependentRoomFlow19")
source = source.replace('        if (tween == null) return null;', '''        if (tween == null) return null;
        if (!tween.IsActive()) return new JObject { ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tween),
            ["elapsed"] = 0, ["duration"] = 0, ["speed"] = tween.timeScale, ["active"] = false, ["playing"] = false };''')
source = source.replace('Read<List<Transform>>(room, "enemyBars")', 'Read<List<BattleHealthIndicator>>(room, "enemyBars")')
source = source.replace('Read<Transform>(room, "heroBar")', 'Read<BattleHealthIndicator>(room, "heroBar")')
source = source.replace('["outcomeCallbackAttached"] = Read<Action<bool>>(room, "outcomeAvailable") != null,',
                        '["outcomeCallbackAttached"] = Read<Action<bool>>(room, "outcomeAvailable") != null,\n                ["bossHealthCallbackAttached"] = Read<Action<int, int, bool>>(room, "bossHealthChanged") != null,')
source = source.replace('SequenceState(Read<Tween>(room, "heroHealthFade"))', 'heroBar ? SequenceState(Read<Tween>(heroBar, "fadeTween")) : null')
source = source.replace('heroBar.GetComponent<SpriteRenderer>().color.a', 'heroBar ? Read<CanvasGroup>(heroBar, "opacity").alpha : 0')
source = source.replace('small.Count(t => t && t.parent.gameObject.activeInHierarchy)', 'small.Count(t => t && t.gameObject.activeInHierarchy)')
source = source.replace('["bossHealth"] = room.bossHealth });', '["bossHealth"] = room.bossHealth, ["healthComponents"] = new JArray(\n                    Read<Dictionary<int, BattleHealthIndicator>>(room, "bars").Select(p => Health(p.Key, p.Value))) });')
source = source.replace('["boss"] = room.bossPresent, ["encounter"] = room.EncounterIndex(),', '''["boss"] = room.bossPresent, ["encounter"] = room.EncounterIndex(),
                ["playingAction"] = Read<FightAction>(room, "playing") == null ? null : JToken.FromObject(Read<FightAction>(room, "playing")),
                ["nextDamage"] = Read<int>(room, "nextDamage"), ["nextImpact"] = Read<int>(room, "nextImpact"),
                ["actionTime"] = Read<float>(room, "actionTime"),''')
source = source.replace('        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,', '''        var numbers = new JArray(UnityEngine.Object.FindObjectsOfType<BattleNumberPresenter>().Select(presenter =>
            new JObject { ["id"] = presenter.GetInstanceID(),
                ["damageTemplate"] = Read<BattleNumberIndicator>(presenter, "damage").name,
                ["healTemplate"] = Read<BattleNumberIndicator>(presenter, "heal").name,
                ["fifoInstances"] = new JArray(
                Read<List<BattleNumberIndicator>>(presenter, "instances").Select((indicator, index) => {
                    var number = Read<BattleBitmapText>(indicator, "number");
                    return new JObject { ["index"] = index, ["id"] = indicator.GetInstanceID(),
                        ["name"] = indicator.name, ["active"] = indicator.gameObject.activeInHierarchy,
                        ["playing"] = Read<bool>(indicator, "playing"), ["shownFrame"] = Read<int>(indicator, "shownFrame"),
                        ["value"] = number ? Read<string>(number, "value") : null,
                        ["position"] = V(indicator.transform.position) };
                })) }));
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,''')
source = source.replace('["progressIndicators"] = indicators };', '["progressIndicators"] = indicators, ["numberPresenters"] = numbers };')
source = source.replace('var position = actor.transform.localPosition;', '''var root = actor.transform.parent.parent;
        var position = root.localPosition;
        var part = actor.transform.parent;
        var rendererPosition = actor.transform.localPosition;
        var rendererScale = actor.transform.localScale;
        var world = root.position;''')
source = source.replace('["speed"] = actor.timeScale };', '''["rendererLocalPosition"] = V(rendererPosition), ["rendererLocalScale"] = V(rendererScale),
            ["partLocalPosition"] = V(part.localPosition), ["partLocalScale"] = V(part.localScale),
            ["logicalWorld"] = V(world), ["speed"] = actor.timeScale };''')
marker = '    private static JObject Inspect()'
assert source.count(marker) == 1
health = '''    private static JArray V(Vector3 value) { return new JArray(value.x, value.y, value.z); }

    private static JObject Health(int participant, BattleHealthIndicator component)
    {
        if (!component) return new JObject { ["participant"] = participant, ["instance"] = null };
        var image = Read<Image>(component, "health");
        var rectangle = (RectTransform)component.transform;
        var corners = new Vector3[4]; image.rectTransform.GetWorldCorners(corners);
        var root = Read<Transform>(component, "modelRoot");
        return new JObject { ["participant"] = participant, ["instance"] = component.GetInstanceID(),
            ["active"] = component.gameObject.activeInHierarchy, ["attached"] = Read<bool>(component, "attached"),
            ["maximum"] = Read<int>(component, "maximum"), ["displayedHealth"] = Read<float>(component, "displayedHealth"),
            ["fill"] = image.fillAmount, ["shieldFill"] = Read<Image>(component, "shield").fillAmount,
            ["morale"] = Read<GameObject>(component, "morale").activeSelf,
            ["elite"] = Read<GameObject>(component, "elite").activeSelf,
            ["shieldIcon"] = Read<GameObject>(component, "shieldIcon").activeSelf,
            ["opacity"] = Read<CanvasGroup>(component, "opacity").alpha,
            ["healthTween"] = SequenceState(Read<Tween>(component, "healthTween")),
            ["fadeTween"] = SequenceState(Read<Tween>(component, "fadeTween")),
            ["healthChangedAtUi"] = Read<double>(component, "healthChangedAtUi"),
            ["fadeChangedAtUi"] = Read<double>(component, "fadeChangedAtUi"),
            ["pivot"] = new JArray(rectangle.pivot.x, rectangle.pivot.y),
            ["size"] = new JArray(rectangle.rect.width, rectangle.rect.height),
            ["imageSize"] = new JArray(image.rectTransform.rect.width, image.rectTransform.rect.height),
            ["position"] = V(rectangle.position), ["imageCorners"] = new JArray(corners.Select(V)),
            ["logicalRoot"] = root ? V(root.position) : null,
            ["textPoint"] = V(Read<Vector3>(component, "textPoint")),
            ["followOffset"] = V(Read<Vector3>(component, "followOffset")) };
    }

'''
source = source.replace(marker, health + marker)
assert 'List<Transform>' not in source
assert 'SpriteRenderer' not in source
(HERE / "IndependentRoomFlow19.cs").write_text(source, encoding="utf8")
print("Prepared external IndependentRoomFlow19.cs; compilation and runtime loading require explicit handoff.")
