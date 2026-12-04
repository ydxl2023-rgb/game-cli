using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Oathx.Sql.Editor
{
    /// <summary>Prevent shipping targets without the native backend included in this package version.</summary>
    public sealed class SqlBuildValidation : IPreprocessBuildWithReport
    {
        /// <summary>Validate native deployment before player construction.</summary>
        public int callbackOrder
        {
            get
            {
                return 0;
            }
        }

        /// <summary>Require the Windows x64 Mono backend bundled and validated by this package.</summary>
        /// <param name="report">Requested player build.</param>
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64
                || PlayerSettings.GetScriptingBackend(BuildTargetGroup.Standalone) != ScriptingImplementation.Mono2x)
                throw new BuildFailedException(
                    "Oathx SQL 0.1 supports Windows x64 Mono. "
                    + "Add and validate native/AOT support before other targets.");
        }
    }
}
