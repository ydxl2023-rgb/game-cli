
module('resmng');
svnnum('$Id$');



propRedPointConfig = {
    [1000]:{ID:1000,Name:"Hero",ParentId:0,Condition:"",Widget:"UIHome",Binding:"skillClick",Style:"Dot",Amount:""},
	[1001]:{ID:1001,Name:"Talent",ParentId:1000,Condition:"canGuide && chiefSelected && talentPoints >= talentCost",Widget:"UICharacter",Binding:"talentClick",Style:"Dot",Amount:"talentPoints"}

}
