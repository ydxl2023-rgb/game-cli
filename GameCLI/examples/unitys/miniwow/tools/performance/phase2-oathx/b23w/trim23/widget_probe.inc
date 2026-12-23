    /// <summary>Wait for the requested life-cycle event rather than assuming disk or frame latency.</summary>
    private IEnumerator WaitWidget(string phase, Func<bool> ready, double timeout)
    {
        double begin = Time.realtimeSinceStartupAsDouble;
        while (!ready() && Time.realtimeSinceStartupAsDouble - begin < timeout)
            yield return null;

        notes.WriteLine("widgetWait\t" + phase + "\t" + (ready() ? "READY" : "TIMEOUT")
            + "\t" + Time.frameCount + "\t" + (Time.realtimeSinceStartupAsDouble - begin));
    }

    /// <summary>Run in a fresh Home session, before opening Heroes or Deployment.</summary>
    private IEnumerator CheckWidgetOwners()
    {
        var ui = UISystem.GetSingleton();
        var manager = UIResourceManager.GetSingleton();
        var cache = (UIDefaultCacher)typeof(UIResourceManager)
            .GetField("cacher", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
        int Count(string key) => cache.Find(key)?.refcount ?? 0;
        bool Pending(string key) => Map(manager, typeof(UIResourceManager), "loading").Contains(key);
        void Check(string test, bool ok, string key)
        {
            notes.WriteLine("widget\t" + test + "\t" + (ok ? "PASS" : "FAIL") + "\t" + Time.frameCount
                + "\t" + key + "\t" + Count(key) + "\t" + Pending(key));
        }

        UnityEngine.UI.Image CreateIcon(float offset)
        {
            var obj = new GameObject("SharedOwnerTest", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var image = obj.GetComponent<UnityEngine.UI.Image>();
            image.rectTransform.SetParent(ui.GetLayer(WidgetLayer.topmost), false);
            image.rectTransform.anchoredPosition = new Vector2(offset, 0);
            image.rectTransform.sizeDelta = new Vector2(150, 150);
            image.raycastTarget = false;

            return image;
        }

        const string key = "assets/data/widgets/hero/images/common_icon_10_7.png";
        const string old = "assets/data/widgets/hero/images/zhiye_03.png";
        const string other = "assets/data/widgets/blacksmith/images/zhiye_03.png";
        var sync = new SyncSprite();
        var pathSync = new SyncImage();
        var left = CreateIcon(-100);
        var right = CreateIcon(100);
        var first = new Oathx.Widget.Property(sync, new List<Component> { left });
        var second = new Oathx.Widget.Property(pathSync, new List<Component> { right });
        int original = Count(key);
        sync.Sync("icon", key, first, left);
        sync.Sync("icon", key.ToUpperInvariant(), first, left);
        pathSync.Sync("icon", key, second, right);
        Check("shared-start", Pending(key), key);
        yield return new WaitForSecondsRealtime(0.8f);
        Check("shared-two", left.sprite && left.sprite == right.sprite && Count(key) == original + 2, key);
        sync.UnSync(first);
        Destroy(left.gameObject);
        yield return new WaitForSecondsRealtime(0.6f);
        Check("other-visible", right.sprite && right.isActiveAndEnabled && Count(key) == original + 1, key);
        int previous = Count(old);
        int different = Count(other);
        pathSync.Sync("icon", old, second, right);
        Check("replacement-visible", right.sprite && Pending(old), old);
        pathSync.Sync("icon", key, second, right);
        yield return new WaitForSecondsRealtime(0.6f);
        Check("late-return", !Pending(old) && Count(old) == previous && right.sprite == cache.Find(key)?.obj, old);

        var clone = CreateIcon(-100);
        var third = new Oathx.Widget.Property(sync, new List<Component> { clone });
        sync.Sync("icon", other, third, clone);
        pathSync.Sync("icon", old, second, right);
        yield return new WaitForSecondsRealtime(0.6f);
        Check("same-name-different-address", Count(other) == different + 1 && Count(old) == previous + 1
            && clone.sprite && right.sprite && Count(key) == original, other);
        var cloneRoot = clone.gameObject;
        Destroy(clone);
        yield return null;
        Check("destroy-component", Count(other) == different && right.sprite && Count(old) == previous + 1, other);
        Destroy(cloneRoot);
        pathSync.Sync("icon", other, second, right);
        Check("cancel-start", Pending(other), other);
        pathSync.UnSync(second);
        Destroy(right.gameObject);
        yield return new WaitForSecondsRealtime(0.5f);
        Check("cancel-return", Count(old) == previous && Count(other) == different && !Pending(other), other);

        const string hero = "assets/data/widgets/hero/uihero.prefab";
        var layer = ui.GetLayer(WidgetLayer.dialog);
        var config = new ConfigAttribute(hero, WidgetLayer.dialog, cacheWidget: false);
        int cancelled = 0;
        UIHero opened = null;
        UIHero waiter = null;
        int primary = 0;
        int secondary = 0;
        ui.LoadAsyncWidget<UIHero>(hero, page => cancelled++, config, layer);
        Check("prefab-pending", Pending(hero), hero);
        ui.CloseWidget(typeof(UIHero), immediate: true);
        bool accepted = ui.OpenWidget<UIHero>(page =>
        {
            primary++;
            opened = page;
        });

        ui.LoadAsyncWidget<UIHero>(hero, page =>
        {
            secondary++;
            waiter = page;
        }, config, layer);

        var otherPage = new ConfigAttribute("other.prefab", WidgetLayer.dialog, cacheWidget: false);
        var secondParent = new GameObject("OtherParent");
        int wrong = 0;
        ui.LoadAsyncWidget(typeof(UIHero), otherPage.path, page => wrong++, otherPage, secondParent.transform);
        yield return WaitWidget("hero", () => !Pending(hero) && primary > 0, 9);
        Check("conflicting-parent-and-path", wrong == 0 && !Pending(otherPage.path) && Count(otherPage.path) == 0, hero);
        Destroy(secondParent);
        notes.WriteLine($"heroResult\taccepted={accepted}\tcancelled={cancelled}\tfirst={primary}\tsecond={secondary}"
            + $"\topened={(opened ? opened.GetInstanceID() : 0)}\twaiter={(waiter ? waiter.GetInstanceID() : 0)}");
        Check("cancel-reopen-ignore-duplicate", accepted && cancelled == 0 && primary == 1 && secondary == 0
            && opened && !waiter && Count(hero) == 1 && !Pending(hero), hero);
        var stats = opened.vm.StatList;
        var from = new VMHeroStat { SectionVisible = true, SectionTitle = "A" };
        var to = new VMHeroStat { SectionVisible = true, SectionTitle = "B" };
        stats.Add(from);
        int last = stats.Count - 1;
        var row = Array.Find(opened.GetComponentsInChildren<UIHeroStat>(true), item => item.vm == from);
        Check("row-added", row, hero);
        stats[last] = to;
        Check("row-replaced", row && row.vm == to, hero);
        stats.Add(from);
        stats.Sort((a, b) => string.CompareOrdinal(a.SectionTitle, b.SectionTitle));
        var thirdStat = new VMHeroStat { SectionVisible = true, SectionTitle = "C" };
        stats[0] = thirdStat;
        var shown = opened.GetComponentsInChildren<UIHeroStat>(true);
        Check("row-sorted", Array.Exists(shown, item => item.vm == thirdStat)
            && Array.Exists(shown, item => item.vm == to) && !Array.Exists(shown, item => item.vm == from), hero);
        stats.Add(thirdStat);
        stats.RemoveAt(2);
        stats[0] = null;
        stats.Clear();
        yield return null;
        Check("row-retired", !row && !Array.Exists(opened.GetComponentsInChildren<UIHeroStat>(true),
            item => item.vm == to || item.vm == thirdStat), hero);
        ui.CloseWidget(typeof(UIHero), immediate: true);
        yield return null;
        Check("prefab-final", primary == 1 && !opened && Count(hero) == 0 && !Pending(hero), hero);

        const string deployment = "assets/data/widgets/battle/uibattledeployment.prefab";
        var host = new GameObject("CacheOwnerTest", typeof(RectTransform));
        host.transform.SetParent(layer, false);
        var cachedConfig = new ConfigAttribute(deployment, WidgetLayer.dialog, cacheWidget: true);
        UIBattleDeployment initial = null;
        UIBattleDeployment reused = null;
        ui.LoadAsyncWidget<UIBattleDeployment>(deployment, page => initial = page, cachedConfig, host.transform);
        yield return WaitWidget("deployment", () => !Pending(deployment) && initial, 8);
        ui.CloseWidget(typeof(UIBattleDeployment), immediate: true);
        Check("cache-hidden", initial && !initial.gameObject.activeSelf && Count(deployment) == 1, deployment);
        ui.OpenWidget<UIBattleDeployment>(page => reused = page);
        Check("cache-reused", initial && reused == initial && initial.gameObject.activeSelf && Count(deployment) == 1,
            deployment);
        var grid = initial.GetComponentInChildren<FancyGridScrollView>(true);
        var cards = initial.vm.Heroes;
        var replacement = new VMBattleDeploymentHero();
        cards.Add(new VMBattleDeploymentHero());
        cards[0] = replacement;
        var items = (IList<VM>)typeof(FancyGridScrollView).GetField("items", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(grid);
        Check("grid-replaced", items.Count == 1 && items[0] == replacement, deployment);
        var nextCard = new VMBattleDeploymentHero();
        cards.Add(nextCard);
        cards.Sort((a, b) => ReferenceEquals(a,b) ? 0 : a == nextCard ? -1 : 1);
        cards[0] = new VMBattleDeploymentHero();
        Check("grid-sorted", items.Count == 2 && items[1] == replacement && items[0] == cards[0], deployment);
        cards.Add(replacement);
        cards.RemoveAt(2);
        cards[0] = null;
        cards.Clear();
        Check("grid-retired", items.Count == 0, deployment);
        Destroy(host);
        yield return null;
        Check("parent-destroy", !initial && Count(deployment) == 0, deployment);
        notes.WriteLine("widget\tfinished");
    }

    /// <summary>Diagnostic only. Missing addresses are intentional and should be logged by the loader.</summary>
    private IEnumerator CheckWidgetError()
    {
        const string bad = "assets/data/widgets/hero/images/missing-test.png";
        const string good = "assets/data/widgets/hero/images/card_5.png";
        var manager = UIResourceManager.GetSingleton();
        var go = new GameObject("FailedIconTest", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var target = go.GetComponent<UnityEngine.UI.Image>();
        var sync = new SyncSprite();
        var property = new Oathx.Widget.Property(sync, new List<Component> { target });
        sync.Sync("icon", good, property, target);
        yield return new WaitForSecondsRealtime(0.6f);
        var sprite = target.sprite;
        for (int i = 0; i < 2; i++)
        {
            sync.Sync("icon", bad, property, target);
            yield return new WaitForSecondsRealtime(0.6f);
            bool ok = sprite && target.sprite == sprite && target.enabled
                && !Map(manager, typeof(UIResourceManager), "loading").Contains(bad);
            notes.WriteLine("widgeterror\tmissing-" + i + "\t" + (ok ? "PASS" : "FAIL"));
        }

        sync.UnSync(property);
        Destroy(go);
        var ui = UISystem.GetSingleton();
        int failures = 0;
        var settings = new ConfigAttribute(bad, WidgetLayer.dialog, cacheWidget: false);
        ui.LoadAsyncWidget<UIHero>(bad, result => failures += result ? 0 : 1, settings, ui.GetLayer(WidgetLayer.dialog));
        yield return WaitWidget("missing-page", () => failures != 0, 2);
        UIHero hero = null;
        int completions = 0;
        ui.OpenWidget<UIHero>(result =>
        {
            completions++;
            hero = result;
        });

        yield return WaitWidget("page-retry", () => completions != 0, 9);
        notes.WriteLine($"retryResult\tfailures={failures}\tcompleted={completions}"
            + $"\topened={(hero ? hero.GetInstanceID() : 0)}");
        notes.WriteLine("widgeterror\tpage-retry\t" + (failures == 1 && completions == 1 && hero ? "PASS" : "FAIL"));
        ui.CloseWidget(typeof(UIHero), immediate: true);
        notes.WriteLine("widgeterror\tfinished");
    }
