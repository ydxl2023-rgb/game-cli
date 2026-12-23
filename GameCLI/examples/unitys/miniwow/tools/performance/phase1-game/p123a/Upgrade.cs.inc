            case "upInn":
            case "upHospital":
            case "quoteInn":
            case "quoteHospital":
            {
                bool innPage = cmd.EndsWith("Inn");
                int facility = innPage ? 60017 : 60018;
                var village = h.village;
                var quests = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                int prior = village.buildings.Level(facility);
                var offer = village.GetBuildingUpgradeStatus(facility, quests, prior);
                bool opened = innPage ? ui.TryGetWidget<UIInn>(out _) : ui.TryGetWidget<UIHospital>(out _);
                notes.WriteLine($"quote\t{facility}\t{prior}\t{offer}\t{opened}");
                if (prior <= 0) break;
                var costs = offer == BuildingUpgradeStatus.Ready ? village.buildings.GetUpgradeCosts(facility) : Array.Empty<BuildingUpgradeCost>();
                for (int pass = 0; pass < 2; pass++)
                {
                    int current = village.buildings.Level(facility);
                    foreach (var cost in costs) notes.WriteLine($"cost\t{pass}\t{cost.itemId}\t{cost.amount}\t{village.Count(cost.itemId)}");
                    foreach (var recipe in village.buildings.GetServices(facility)) notes.WriteLine($"recipe\t{pass}\t{current}\t{recipe.materialId}\t{recipe.productId}\t{recipe.price}\t{recipe.seconds:R}\t{recipe.recoveryPercent}");
                    if (pass > 0 || !cmd.StartsWith("up") || !opened || offer != BuildingUpgradeStatus.Ready) break;
                    Component owner = innPage ? (Component)(ui.TryGetWidget<UIInn>(out var ip) ? ip : null) : (ui.TryGetWidget<UIHospital>(out var hp) ? hp : null);
                    var mask = BindingFlags.NonPublic | BindingFlags.Instance;
                    var panel = owner.GetType().GetField("presentation",mask).GetValue(owner);
                    var shown = (Config.HomeBuildingLevel)panel.GetType().GetField("buildingLevel",mask).GetValue(panel);
                    var btn = (UnityEngine.UI.Button)panel.GetType().GetField("upgradeButton",mask).GetValue(panel);
                    if (shown.BuildingID != facility || shown.Level != prior || !btn.isActiveAndEnabled || !btn.IsInteractable()) throw new Exception("Upgrade unavailable");
                    var rt = (RectTransform)btn.transform;
                    var cv = btn.GetComponentInParent<Canvas>().rootCanvas;
                    var pos = RectTransformUtility.WorldToScreenPoint(cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera,rt.TransformPoint(rt.rect.center));
                    var evt = new PointerEventData(EventSystem.current){position=pos};
                    var buttons = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(evt,buttons);
                    if(buttons.Count==0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(buttons[0].gameObject)!=btn.gameObject) throw new Exception("Upgrade covered");
                    notes.WriteLine("clicked " + ExecuteEvents.Execute(btn.gameObject,evt,ExecuteEvents.pointerClickHandler));
                }
                break;
            }
