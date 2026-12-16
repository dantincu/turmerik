using Microsoft.Extensions.DependencyInjection;
using Turmerik.Core.Dependencies;
using Turmerik.Core.DriveExplorer;
using Turmerik.Core.Helpers;
using Turmerik.Core.LocalDeviceEnv;
using Turmerik.Dependencies;
using Turmerik.NetCore.ConsoleApps.MoveFsDirPairs;
using Turmerik.NetCore.Dependencies;
using MkFsDirPairsSetData = Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData;
using UpdateNoteChildren = Turmerik.NetCore.ConsoleApps.UpdateNoteChildren;
using UpdFsDirPairsIdxes = Turmerik.NetCore.ConsoleApps.UpdFsDirPairsIdxes;

var services = TrmrkCoreServices.RegisterAll(
    new ServiceCollection());

TrmrkServices.RegisterAll(services);

DriveExplorerH.AddFsRetrieverAndExplorer(
    services, null, true);

services.AddSingleton<IAppEnv, AppEnv>();
services.AddSingleton<UpdFsDirPairsIdxes.IdxesUpdater>();
services.AddNoteChildrenUpdaterServices();
services.AddSingleton<MkFsDirPairsSetData.IMkFsDirPairsDataContainer, MkFsDirPairsSetData.MkFsDirPairsDataContainer>();
services.AddTransient<IProgramComponent, ProgramComponent>();
services.AddTransient<UpdateNoteChildren.IProgramComponent, UpdateNoteChildren.ProgramComponent>();
var svcProv = services.BuildServiceProvider();

await ConsoleH.TryExecuteAsync(
    async () =>
    {
        var program = svcProv.GetRequiredService<IProgramComponent>();
        await program.RunAsync(args);
    },
    false);
