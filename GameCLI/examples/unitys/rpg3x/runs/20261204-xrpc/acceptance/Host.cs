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
            constConfig = Load<Const>();
            characterConfig = Load<Character>();
            attrConfig = Load<Attr>();
            skillConfig = Load<Skill>();
            skillAttrConfig = Load<SkillAttr>();
            talentConfig = Load<Talent>();
            talentAttrConfig = Load<TalentAttr>();
            itemConfig = Load<Item>();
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
    }
}
namespace Oathx.Rpc { public class XNetPacket { } }

namespace Oathx.Rpc
{
    public static class XNetRpc
    {
        public static string method;
        public static object request;

        public static void CallHttpServer<T>(string name, object body, Action<int, T> complete)
        {
            method = name;
            request = body;
            complete(200, default(T));
        }
    }
}
