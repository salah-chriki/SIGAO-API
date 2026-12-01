# CPU profile — `api-50vu.speedscope.json.gz`

459.0 s of on-CPU managed thread time (CPU_TIME stacks) across all threads.

## By area (innermost recognised frame)

| % | area |
|---:|---|
| 30.9 | app code |
| 29.6 | GC |
| 22.6 | SqlClient |
| 13.2 | EF Core |
| 1.7 | collections |
| 1.1 | networking |
| 0.4 | ASP.NET Core |
| 0.3 | strings |
| 0.2 | System.Text.Json |
| 0.1 | LINQ |
| 0.0 | text/encoding |
| 0.0 | Serilog |
| 0.0 | async machinery |

## Hottest methods — exclusive (self time)

| % | method |
|---:|---|
| 18.7 | `System.Private.CoreLib.il!System.Threading.LowLevelLifoSemaphore.Wait(int32,bool)` |
| 16.8 | `System.Private.CoreLib.il!System.Threading.Thread.<PollGC>g__PollGCWorker|70_0()` |
| 12.6 | `System.Private.CoreLib.il!System.GC.RunFinalizers()` |
| 12.0 | `System.Private.CoreLib.il!System.Threading.Monitor.Enter_Slowpath(class System.Object)` |
| 10.3 | `System.Private.CoreLib.il!System.Reflection.Emit.DynamicMethod.CreateDelegate(class System.Type,class System.Object)` |
| 5.3 | `System.Private.CoreLib.il!System.Threading.LowLevelLifoSemaphore.ReleaseCore(int32)` |
| 4.6 | `System.Private.CoreLib.il!System.Threading.PortableThreadPool+WorkerThread.WorkerThreadStart()` |
| 3.6 | `Microsoft.Data.SqlClient!Microsoft.Data.SqlClient.TdsParserStateObject.ReadAsyncCallback(int,value class Microsoft.Data.SqlClient.PacketHandle,unsigned int32)` |
| 3.3 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object)` |
| 3.3 | `System.Private.CoreLib.il!System.Threading.LowLevelLifoSemaphore.WaitForSignal(int32)` |
| 1.8 | `Microsoft.Data.SqlClient!Microsoft.Data.SqlClient.TdsParserStateObject.ReadSni(class System.Threading.Tasks.TaskCompletionSource`1<class System.Object>)` |
| 1.6 | `sigao.api!ProjectHistory..ctor()` |
| 1.1 | `System.Net.Sockets.il!System.Net.Sockets.SocketAsyncEventArgs.DoOperationSendMultiBuffer(class System.Net.Sockets.SafeSocketHandle)` |
| 0.5 | `sigao.api!Dao..ctor()` |
| 0.3 | `sigao.api!sigao.api.Models.Market..ctor()` |
| 0.3 | `sigao.api!sigao.api.Models.Bid..ctor()` |
| 0.3 | `sigao.api!ProjectMaster..ctor()` |
| 0.2 | `System.Private.CoreLib.il!System.Buffer.MemmoveInternal(unsigned int8&,unsigned int8&,unsigned int)` |
| 0.2 | `System.Private.CoreLib.il!System.Threading.WaitHandle.WaitOneNoCheck(int32,bool,class System.Object,value class WaitHandleWaitSourceMap)` |
| 0.2 | `?!?` |
| 0.2 | `sigao.api!sigao.api.Models.Lot..ctor()` |
| 0.1 | `System.Private.CoreLib.il!System.DefaultBinder.SelectMethod(value class System.Reflection.BindingFlags,class System.Reflection.MethodBase[],class System.Type[],` |
| 0.1 | `Microsoft.Data.SqlClient!Microsoft.Data.SqlClient.SqlDataReader.ReadAsyncExecute(class System.Threading.Tasks.Task,class System.Object)` |
| 0.1 | `Microsoft.Data.SqlClient!Microsoft.Data.SqlClient.TdsParserStateObject.TryReadString(int32,class System.String&)` |
| 0.1 | `System.Private.CoreLib.il!System.Threading.PortableThreadPool+IOCompletionPoller.Poll()` |

## Hottest app/framework methods — inclusive

| % | method |
|---:|---|
| 100.0 | `Process64 Salah (5076) Args:   --urls http://localhost:5010 --environment Production --ConnectionStrings:DefaultConnection=Server=.\SQLEXPRESS01;Database=SIGAO_` |
| 41.3 | `System.Private.CoreLib.il!System.Threading.Tasks.AwaitTaskContinuation.RunOrScheduleAction(class System.Runtime.CompilerServices.IAsyncStateMachineBox,bool)` |
| 38.8 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,Microsoft.EntityFrameworkCore.Query.Int` |
| 24.4 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,Microsoft.EntityFrameworkCore.Storage.R` |
| 24.3 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1[System.__Canon].SetExistingTaskResult(class System.Threading.Tasks.Task`1<!0>` |
| 24.2 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Boolean,Microsoft.EntityFrameworkCore.Query.Int` |
| 24.2 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1[System.Boolean].SetExistingTaskResult(class System.Threading.Tasks.Task`1<!0>` |
| 24.1 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Boolean,Microsoft.EntityFrameworkCore.SqlServer` |
| 24.1 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Boolean,Microsoft.EntityFrameworkCore.Query.Int` |
| 23.8 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,Microsoft.EntityFrameworkCore.Query.Int` |
| 18.8 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.Entity` |
| 5.3 | `Microsoft.EntityFrameworkCore!Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions+<ToListAsync>d__67`1[System.__Canon].MoveNext()` |
| 5.1 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,Microsoft.EntityFrameworkCore.EntityFra` |
| 4.9 | `Microsoft.EntityFrameworkCore!Microsoft.EntityFrameworkCore.ChangeTracking.Internal.StateManager.StartTrackingFromQuery(class Microsoft.EntityFrameworkCore.Meta` |
| 3.3 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.RuntimeHelpers.<GetHashCode>g__GetHashCodeWorker|15_0(class System.Object)` |
| 2.9 | `System.Text.Json.il!System.Text.Json.Serialization.JsonConverter`1[System.__Canon].WriteCore(class System.Text.Json.Utf8JsonWriter,!0&,class System.Text.Json.Js` |
| 2.9 | `System.Text.Json.il!System.Text.Json.Serialization.JsonCollectionConverter`2[System.__Canon,System.__Canon].OnTryWrite(class System.Text.Json.Utf8JsonWriter,!0,` |
| 2.8 | `System.Text.Json.il!System.Text.Json.Serialization.Converters.IEnumerableDefaultConverter`2[System.__Canon,System.__Canon].OnWriteResume(class System.Text.Json.` |
| 2.3 | `System.Text.Json.il!System.Text.Json.Serialization.Converters.ObjectDefaultConverter`1[System.__Canon].OnTryWrite(class System.Text.Json.Utf8JsonWriter,!0,class` |
| 1.9 | `sigao.api!sigao.api.Services.ProjectService+<GetAllAsync>d__11.MoveNext()` |
| 1.9 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,sigao.api.Services.ProjectService+<GetA` |
| 1.9 | `sigao.api!ProjectHistory..ctor()` |
| 1.8 | `sigao.api!sigao.api.Controllers.ProjectsController+<GetAll>d__5.MoveNext()` |
| 1.8 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,sigao.api.Controllers.ProjectsControlle` |
| 1.6 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.AspNet` |
| 1.5 | `Microsoft.AspNetCore.Mvc.Core.il!Microsoft.AspNetCore.Mvc.Infrastructure.ControllerActionInvoker+<<InvokeNextActionFilterAsync>g__Awaited|10_0>d.MoveNext()` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.__Canon,Microsoft.AspNetCore.Mvc.Infrastructure` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.AspNet` |
| 1.5 | `Microsoft.AspNetCore.Mvc.Core.il!Microsoft.AspNetCore.Mvc.Infrastructure.ControllerActionInvoker+<<InvokeActionMethodAsync>g__Awaited|12_0>d.MoveNext()` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.AspNet` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.AspNet` |
| 1.5 | `Microsoft.AspNetCore.Mvc.Core.il!Microsoft.AspNetCore.Mvc.Infrastructure.ControllerActionInvoker+<<InvokeInnerFilterAsync>g__Awaited|13_0>d.MoveNext()` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.IO.Pipelines.FlushResult,Microsoft.AspNetCore.S` |
| 1.5 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,System.Text.Json` |
| 0.9 | `Microsoft.AspNetCore.Authentication.il!Microsoft.AspNetCore.Authentication.AuthenticationMiddleware+<Invoke>d__6.MoveNext()` |
| 0.9 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncTaskMethodBuilder`1+AsyncStateMachineBox`1[System.Threading.Tasks.VoidTaskResult,Microsoft.AspNet` |
| 0.9 | `Microsoft.AspNetCore.HostFiltering.il!Microsoft.AspNetCore.HostFiltering.HostFilteringMiddleware.Invoke(class Microsoft.AspNetCore.Http.HttpContext)` |
| 0.9 | `Microsoft.AspNetCore.HttpsPolicy.il!Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware.Invoke(class Microsoft.AspNetCore.Http.HttpContext)` |
| 0.9 | `Microsoft.AspNetCore.Authentication.il!Microsoft.AspNetCore.Authentication.AuthenticationMiddleware.Invoke(class Microsoft.AspNetCore.Http.HttpContext)` |
| 0.9 | `System.Private.CoreLib.il!System.Runtime.CompilerServices.AsyncMethodBuilderCore.Start(!!0&)` |