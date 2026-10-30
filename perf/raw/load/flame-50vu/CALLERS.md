# Callers of hot frames (50 VUs, on-CPU managed time)

## Monitor.Enter_Slowpath: 55.0 s

Immediate callers (innermost first):
- 92% `0>) <- Microsoft.Data.SqlClient.SqlDataReader.ReadAsync <- y.Internal.BufferedDataReader+BufferedDataRecord+<InitializeAsync>d__90.MoveNext <- System.Threading.ExecutionContext.RunInternal`
- 1% `0>) <- Microsoft.Data.SqlClient.SqlDataReader.ReadAsync <- y.Internal.BufferedDataReader+BufferedDataRecord+<InitializeAsync>d__90.MoveNext <- yFrameworkCore.Query.Internal.BufferedDataReader+<InitializeAsync>d__27.MoveNext`
- 1% `0>) <- ontinuationResultTaskFromResultTask`2[System.__Canon,System.__Canon].InnerInvoke <- System.Threading.ExecutionContext.RunFromThreadPoolDispatchLoop <- System.Threading.Tasks.Task.ExecuteWithThreadLocal`
- 1% `trel.Core.Internal.Infrastructure.PipeWriterHelpers.ConcurrentPipeWriter.Advance <- System.Text.Json.Utf8JsonWriter.Grow <- System.Text.Json.Utf8JsonWriter.WriteStringIndented <- System.Text.Json.JsonSerializerOptions,value class System.Text.Json.WriteStack&)`

Innermost app frame:
- 97% `(none)`
- 2% `sigao.api.Middleware.DocumentApiExceptionMiddleware+<InvokeAsync>d__4.MoveNext`
- 1% `sigao.api.Controllers.ProjectsController+<GetAll>d__5.MoveNext`
- 0% `sigao.api.Utilities.UserAccessHelper+<GetUserAccessListsAsync>d__0.MoveNext`

## DynamicMethod.CreateDelegate: 47.3 s

Immediate callers (innermost first):
- 71% `dynamicClass.lambda_method2040 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext <- System.Threading.ExecutionContext.RunInternal`
- 9% `dynamicClass.lambda_method3451 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext <- System.Threading.ExecutionContext.RunInternal`
- 6% `dynamicClass.lambda_method1692 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- Internal.SplitQueryingEnumerable`1+AsyncEnumerator[System.__Canon].MoveNextAsync <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext`
- 5% `dynamicClass.lambda_method1387 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- EntityFrameworkQueryableExtensions+<ToListAsync>d__67`1[System.__Canon].MoveNext <- System.Threading.ExecutionContext.RunInternal`

Innermost app frame:
- 100% `(none)`
- 0% `sigao.api.Repositories.ProjectRepository+<LoadLotsAsync>d__2.MoveNext`
- 0% `sigao.api.Utilities.UserAccessHelper+<GetUserAccessListsAsync>d__0.MoveNext`
- 0% `sigao.api.Repositories.ProjectRepository+<LoadHistoryAsync>d__3.MoveNext`

## StartTrackingFromQuery: 22.6 s

Immediate callers (innermost first):
- 54% `dynamicClass.lambda_method2040 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext <- System.Threading.ExecutionContext.RunInternal`
- 15% `dynamicClass.lambda_method1692 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- Internal.SplitQueryingEnumerable`1+AsyncEnumerator[System.__Canon].MoveNextAsync <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext`
- 9% `dynamicClass.lambda_method1906 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- Internal.SplitQueryingEnumerable`1+AsyncEnumerator[System.__Canon].MoveNextAsync <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext`
- 8% `dynamicClass.lambda_method3451 <- eryingEnumerable`1+AsyncEnumerator+<MoveNextAsync>d__21[System.__Canon].MoveNext <- e.EntityFrameworkQueryableExtensions+<LoadAsync>d__98`1[System.__Canon].MoveNext <- System.Threading.ExecutionContext.RunInternal`

Innermost app frame:
- 100% `(none)`

## PollGCWorker: 77.3 s

Immediate callers (innermost first):
- 23% `Microsoft.Data.SqlClient.TdsParserStateObject.ReadAsyncCallback <- Microsoft.Data.SqlClient.SNILoadHandle.ReadDispatcher <- Thread  <- Threads`
- 10% `System.Threading.LowLevelLifoSemaphore.Wait <- System.Threading.PortableThreadPool+WorkerThread.WorkerThreadStart <- System.Threading.Thread.StartCallback <- Thread `
- 9% `System.Buffer.BulkMoveWithWriteBarrier <- System.Text.Json.JsonSerializerOptions,value class System.Text.Json.WriteStack&) <- System.Text.Json.JsonSerializerOptions,value class System.Text.Json.WriteStack&) <- .Serialization.Metadata.JsonPropertyInfo`1[System.__Canon].GetMemberAndWriteJson`
- 7% `System.Threading.ThreadPoolWorkQueue.Dispatch <- System.Threading.PortableThreadPool+WorkerThread.WorkerThreadStart <- System.Threading.Thread.StartCallback <- Thread `

Innermost app frame:
- 80% `(none)`
- 7% `sigao.api.Controllers.ProjectsController+<GetAll>d__5.MoveNext`
- 2% `sigao.api.Mappers.ProjectMapper.ToDto`
- 2% `sigao.api.Mappers.ProjectMapper.ToRevisionDto`

## RunFinalizers: 58.4 s

Immediate callers (innermost first):
- 100% `Thread  <- Threads <-  <- Process64 Salah `

Innermost app frame:
- 100% `(none)`

