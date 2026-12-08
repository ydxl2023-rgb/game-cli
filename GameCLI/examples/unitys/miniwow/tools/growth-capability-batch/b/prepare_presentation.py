from pathlib import Path
import json
root=Path.cwd();out=root/'tools/growth-capability-batch/b';candidate=out/'candidate';base=out/'base'
def ensure(rel):
 if not (candidate/rel).exists():
  for folder in [candidate,base]:p=folder/rel;p.parent.mkdir(parents=True,exist_ok=True);p.write_text((root/rel).read_text(encoding='utf8'),encoding='utf8')
def update(rel,old,new):
 ensure(rel);p=candidate/rel;s=p.read_text(encoding='utf8');assert old in s,rel+':'+old[:60];p.write_text(s.replace(old,new,1),encoding='utf8')
def binding(rel,field,comment):
 ensure(rel);p=candidate/rel;s=p.read_text(encoding='utf8');i=s.rfind('}');s=s[:i]+f'    /// <summary>{comment}</summary>\n    [Binding(typeof(SyncSprite))]\n    string {field};\n'+s[i:];p.write_text(s,encoding='utf8')
for name,field in [('VMBlacksmithEntry','qualityFrame'),('VMBlacksmithHero','equipmentFrame'),('VMBlacksmithConfirm','qualityFrame'),('VMBlacksmithUpgradeEntry','qualityFrame')]:binding(f'client/Assets/Scripts/Systems/Blacksmith/VM/{name}.cs',field,'Original configured equipment-quality frame for the actual recipe.')
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs'
update(rel,'                row.Equipment = Config.Excel.blacksmithRecipeConfig[item.recipeId].IconPath;','                row.Equipment = Config.Excel.blacksmithRecipeConfig[item.recipeId].IconPath;\n                row.EquipmentFrame = Config.Excel.blacksmithRecipeConfig[item.recipeId].QualityFramePath;')
update(rel,'            Icon = recipe.IconPath,','            Icon = recipe.IconPath,\n            QualityFrame = recipe.QualityFramePath,')
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmithConfirm.cs'
update(rel,'        vm.EquipmentIcon = recipe.IconPath;','        vm.EquipmentIcon = recipe.IconPath;\n        vm.QualityFrame = recipe.QualityFramePath;')
rel='client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmithUpgrade.cs'
update(rel,'                Icon = recipe.IconPath,','                Icon = recipe.IconPath,\n                QualityFrame = recipe.QualityFramePath,')
rel='client/Assets/Scripts/Systems/Home/Scene/HomeEquipmentPurchaseView.cs'
update(rel,'        /// <summary>Original configuration tier, displayed as tier multiplied by ten.</summary>', '''        /// <summary>Original configured quality-controller frame for this actual recipe.</summary>
        public Sprite qualityFrame;

        /// <summary>Original configuration tier, displayed as tier multiplied by ten.</summary>''')
update(rel,'        result.Show(source.icon, source.tier, source.stars,','        result.Show(source.icon, source.qualityFrame, source.tier, source.stars,')
rel='client/Assets/Scripts/Systems/Home/Scene/HomeEquipmentPurchaseResult.cs'
update(rel,'    /// <summary>Original tier label within CommonEquipment.</summary>', '''    /// <summary>Original CommonEquipment quality-controller frame bound by native authoring.</summary>
    [SerializeField]
    private Image qualityFrame;

    /// <summary>Original tier label within CommonEquipment.</summary>''')
update(rel,'    /// <param name="sourceTier">Original equipment tier.</param>','    /// <param name="frame">Original configured equipment quality frame.</param>\n    /// <param name="sourceTier">Original equipment tier.</param>')
update(rel,'public void Show(Sprite sprite, int sourceTier, int sourceStars, string praise)','public void Show(Sprite sprite, Sprite frame, int sourceTier, int sourceStars, string praise)')
update(rel,'        icon.sprite = sprite;','        icon.sprite = sprite;\n        qualityFrame.sprite = frame;')
# Source contract adds one visual column only; ordinary recipe values remain as captured.
p=out/'configuration-contract.json';d=json.loads(p.read_text(encoding='utf8'))
for r in d['sheets']['BlacksmithRecipe']:r['QualityFramePath']='Assets/Data/Widgets/Common/Icons/common_bg_'+('21' if r['Quality']==0 else '22')+'.png'
d['newColumns']={'BlacksmithRecipe':[['QualityFramePath','string','Original CommonEquipment quality-controller image']]}
p.write_text(json.dumps(d,ensure_ascii=True,indent=2),encoding='utf8')
print('Prepared recipe quality and existing world result extension')
