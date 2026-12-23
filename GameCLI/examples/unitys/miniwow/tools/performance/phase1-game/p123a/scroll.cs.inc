            case "scrollDown":
            case "scrollUp":
                if (!UISystem.GetSingleton().TryGetWidget<UIBattleDeployment>(out var deploymentPage))
                    throw new InvalidOperationException("No deployment page");
                var data = new PointerEventData(EventSystem.current);
                data.scrollDelta = Vector2.up * (cmd == "scrollDown" ? -600 : 600);
                foreach (var scroll in deploymentPage.GetComponentsInChildren<FancyScrollView.Scroller>())
                {
                    float before = scroll.Position;
                    ExecuteEvents.Execute(scroll.gameObject, data, ExecuteEvents.scrollHandler);
                    notes.WriteLine("scroll\t" + scroll.name + "\t" + before + "\t" + scroll.Position);
                }
                return;

            case "Tank":
            case "Ranger":
            case "Healer":
            case "Captain":
            case "Mage":
            case "All":
                if (!ui.TryGetWidget<UIBattleDeployment>(out var filterPage))
                    throw new InvalidOperationException("Missing deployment");
                var kind = Enum.Parse(typeof(BattleDeploymentTradeFilter), cmd);
                notes.WriteLine("singleFilter " + cmd + " " + typeof(UIBattleDeployment)
                    .GetMethod("SelectFilter",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(filterPage,new[]{kind}));
                return;
