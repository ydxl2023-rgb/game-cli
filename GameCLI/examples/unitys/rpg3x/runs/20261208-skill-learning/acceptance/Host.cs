using Newtonsoft.Json.Linq;

namespace Oathx.Entity
{
    public class XEntity : XNumerical
    {
        public bool dirty;

        public XEntity(int id = 0) { }

        public virtual void Destroy() { }
    }

    public sealed class InitializeAttribute : System.Attribute { }
}

namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            chapterConfig = Load<Chapter>();
            taskConfig = Load<Config.Task>();
            taskChapterConfig = Load<TaskChapter>();
            constConfig = Load<Const>();
            characterConfig = Load<Character>();
            attrConfig = Load<Attr>();
            skillConfig = Load<Skill>();
            skillAttrConfig = Load<SkillAttr>();
            talentConfig = Load<Talent>();
            talentAttrConfig = Load<TalentAttr>();
            itemConfig = Load<Item>();
            loginServerConfig = Load<LoginServer>();
        }

        static Dictionary<int, T> Load<T>()
        {
            return JObject.Parse(File.ReadAllText("../../../client/Assets/Data/Jsons/Excels/"
                + typeof(T).Name + "Config.bytes"))["data"].ToObject<Dictionary<int, T>>();
        }
    }
}

namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(object value) { }
        public static void LogError(object value) { }
        public static void LogWarning(object value) { }
    }
}
