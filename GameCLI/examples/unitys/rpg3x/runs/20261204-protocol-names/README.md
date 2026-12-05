# 协议方法名与命名空间核对

产品方法 ReqHost/ReqLogin 改为 Host/Login；DTO ReqHost/ReqLogin 保持。声明、生成发送入口调用、LocalServer、LoginSystem 接收和 nameof 回复名称同步。方法 hash/HTTP 路由名随之改变，未来服务端需使用 Host/Login；不声称旧远端接口兼容。

acceptance/results.txt：复用原完整链路验收，63 项通过。执行需 cwd=acceptance，dotnet run --project Acceptance.csproj。

namespace-probe 使用已部署 WidgetGenerator.dll 和最小同名/同枚举值属性桩，只验证生成代码编译，不作为 runtime 验收。NamespacedInterface.cs.txt 放入 Protocol.cs 后编译 CS0246（result.txt）；NamespacedDto.cs.txt 放入 Protocol.cs 后编译通过（dto-only-result.txt）。当前 Protocol.cs 留存成功的 DTO 示例。生产生成器未改，产品尚未加入命名空间。

Unity compile --wait 完成，Console error=0。此次纯命名改动未重复 Play 场景回归。
