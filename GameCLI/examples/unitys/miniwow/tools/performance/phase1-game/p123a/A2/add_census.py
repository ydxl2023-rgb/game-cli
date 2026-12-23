"""Produce optional test-only additions for an isolated AuditProbe, preserving its original TSV formats."""
from pathlib import Path
import sys

insert = r'''
            var manager = UIResourceManager.GetSingleton();
            int pending = Map(manager, typeof(UIResourceManager), "loading").Count;
            notes.WriteLine("pending\t" + step + "\t" + pending);
            using (var warm = new StreamWriter(root + "warm" + step + ".tsv"))
            {
                var flag = typeof(UIAsset).GetField("preloaded", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (DictionaryEntry pair in assets)
                {
                    if ((bool)flag.GetValue(pair.Value))
                        warm.WriteLine(pair.Key);
                }
            }

            using (var instances = new StreamWriter(root + "owners" + step + ".tsv"))
            {
                foreach (var item in all)
                {
                    if (item is Component component && component && (item is UIHero || item is UIBattleDeployment
                        || item is UnityEngine.UI.Image) && component.gameObject.scene.IsValid())
                    {
                        var page = component.GetComponentInParent<UIHero>(true);
                        var deploy = component.GetComponentInParent<UIBattleDeployment>(true);
                        if (component is UIHero || component is UIBattleDeployment)
                            instances.WriteLine("page\t" + component.GetType().Name + "\t" + component.GetInstanceID()
                                + "\t" + component.gameObject.activeInHierarchy);

                        if ((page || deploy) && component is UnityEngine.UI.Image image && image.sprite)
                            instances.WriteLine("image\t" + (deploy ? deploy.GetInstanceID() : page.GetInstanceID())
                                + "\t" + image.GetInstanceID() + "\t" + image.gameObject.activeInHierarchy
                                + "\t" + image.sprite.GetInstanceID());
                    }
                }
            }
'''
if __name__ == '__main__':
    src, dst = map(Path, sys.argv[1:])
    text = src.read_text(encoding='utf-8-sig')
    marker = '            int refs=0;'
    if text.count(marker) != 1:
        raise ValueError('Unexpected probe version')
    with dst.open('x', encoding='utf-8') as output:
        output.write(text.replace(marker, insert + marker))
