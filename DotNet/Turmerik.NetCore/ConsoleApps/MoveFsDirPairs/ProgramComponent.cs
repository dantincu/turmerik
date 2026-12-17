using System;
using System.Collections.Generic;
using System.Text;
using Turmerik.Core.ConsoleApps;
using Turmerik.Core.DriveExplorer;
using Turmerik.Core.FileSystem;
using Turmerik.Core.Helpers;
using Turmerik.Core.LocalDeviceEnv;
using Turmerik.Core.TextParsing;
using Turmerik.Core.TextParsing.IndexesFilter;
using Turmerik.Core.TextSerialization;
using Turmerik.DirsPair;
using Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData;
using Turmerik.NetCore.Config;
using Turmerik.NetCore.ConsoleApps.UpdFsDirPairsIdxes;
using Turmerik.Notes.Core;
using static Turmerik.NetCore.ConsoleApps.UpdFsDirPairsIdxes.ProgramComponent;

namespace Turmerik.NetCore.ConsoleApps.MoveFsDirPairs
{
    public interface IProgramComponent
    {
        Task RunAsync(string[] args);
        Task RunAsync(ProgramArgs pgArgs);
        ProgramArgs ParseArgs(string[] args);
        Task<ProgramArgs> NormalizeArgsAsync(ProgramArgs pgArgs);
    }

    public class ProgramComponent : IProgramComponent
    {
        public const string WORK_DIR = "wd";
        public const string SRC_FROM_SECTIONS = "s";
        public const string SRC_PATH = "s";
        public const string DESTN_PATH = "d";
        public const string OVERRIDDEN_DESTN_PATH = "od";

        private readonly IJsonConversion jsonConversion;
        private readonly IConsoleArgsParser _consoleArgsParser;
        private readonly IMkFsDirPairsDataContainer _dataContainer;
        private readonly ITextMacrosReplacer _textMacrosReplacer;
        private readonly IIdxesFilterParser _idxesFilterParser;
        private readonly IdxesUpdater _idxesUpdater;
        private readonly UpdateNoteChildren.IProgramComponent _updateNoteChildrenProgramComponent;
        private readonly IExistingDirPairsRetriever _existingDirPairsRetriever;
        private readonly DirsPairConfig _config;
        private readonly IDirsPairConfigLoader _dirsPairConfigLoader;
        private readonly NotesAppConfigMtbl _notesConfig;
        private readonly INotesAppConfigLoader _notesAppConfigLoader;
        private readonly NoteDirsPairConfigMtbl _noteDirsPairCfg;
        private readonly ILocalDevicePathMacrosRetriever _localDevicePathMacrosRetriever;

        public ProgramComponent(
            IJsonConversion jsonConversion,
            IConsoleArgsParser consoleArgsParser,
            IMkFsDirPairsDataContainer dataContainer,
            ITextMacrosReplacer textMacrosReplacer,
            IIdxesFilterParser idxesFilterParser,
            IdxesUpdater idxesUpdater,
            UpdateNoteChildren.IProgramComponent updateNoteChildrenProgramComponent,
            IExistingDirPairsRetrieverFactory existingDirPairsRetrieverFactory,
            IDirsPairConfigLoader dirsPairConfigLoader,
            INotesAppConfigLoader notesAppConfigLoader,
            ILocalDevicePathMacrosRetriever localDevicePathMacrosRetriever)
        {
            jsonConversion = jsonConversion ?? throw new ArgumentNullException(
                nameof(jsonConversion));

            _consoleArgsParser = consoleArgsParser ?? throw new ArgumentNullException(
                nameof(consoleArgsParser));

            _dataContainer = dataContainer ?? throw new ArgumentNullException(
                nameof(dataContainer));

            _textMacrosReplacer = textMacrosReplacer ?? throw new ArgumentNullException(
                nameof(textMacrosReplacer));

            _idxesFilterParser = idxesFilterParser ?? throw new ArgumentNullException(
                nameof(idxesFilterParser));

            _idxesUpdater = idxesUpdater ?? throw new ArgumentNullException(
                nameof(idxesUpdater));

            _updateNoteChildrenProgramComponent = updateNoteChildrenProgramComponent ?? throw new ArgumentNullException(
                nameof(updateNoteChildrenProgramComponent));

            _dirsPairConfigLoader = dirsPairConfigLoader ?? throw new ArgumentNullException(
                nameof(dirsPairConfigLoader));

            _notesAppConfigLoader = notesAppConfigLoader ?? throw new ArgumentNullException(
                nameof(notesAppConfigLoader));

            _config = _dirsPairConfigLoader.LoadConfig();
            _notesConfig = _notesAppConfigLoader.LoadConfig();

            _noteDirsPairCfg = _notesConfig.NoteDirPairs;

            _existingDirPairsRetriever = existingDirPairsRetrieverFactory.Retriever(
                _notesConfig.GetNoteDirPairs());

            _localDevicePathMacrosRetriever = localDevicePathMacrosRetriever ?? throw new ArgumentNullException(
                nameof(localDevicePathMacrosRetriever));
        }

        public async Task RunAsync(string[] args)
        {
            var pgArgs = ParseArgs(args);
            await RunAsync(pgArgs);
        }

        public async Task RunAsync(ProgramArgs pgArgs)
        {
            pgArgs = await NormalizeArgsAsync(pgArgs);
            var wka = await GetWorkArgsAsync(pgArgs);
            GetResultMap(wka);
            GetLoopWorkArgsItemsList(wka);

            foreach (var loopWka in wka.LoopWorkArgsItemsList)
            {
                var srcDirPath = Path.Combine(wka.Args.SrcPath, loopWka.ShortDirName);
                var trgDirPath = Path.Combine(wka.Args.DestnPath, loopWka.NewShortDirName);
                FsH.MoveDirectory(srcDirPath, trgDirPath);

                srcDirPath = Path.Combine(wka.Args.SrcPath, loopWka.FullDirName);
                trgDirPath = Path.Combine(wka.Args.DestnPath, loopWka.NewFullDirName);
                FsH.MoveDirectory(srcDirPath, trgDirPath);
            }

            if (_notesConfig.NoteDirPairs.SerializeToJson ?? false)
            {
                await _updateNoteChildrenProgramComponent.RunAsync(
                    new UpdateNoteChildren.ProgramArgs
                    {
                        LocalDevicePathsMap = pgArgs.LocalDevicePathsMap,
                        WorkDir = wka.Args.SrcPath
                    });

                await _updateNoteChildrenProgramComponent.RunAsync(
                    new UpdateNoteChildren.ProgramArgs
                    {
                        LocalDevicePathsMap = pgArgs.LocalDevicePathsMap,
                        WorkDir = wka.Args.DestnPath
                    });
            }
        }

        public ProgramArgs ParseArgs(string[] args) => _consoleArgsParser.Parse<ProgramArgs>(new(args)
        {
            ArgsFactory = () => new ProgramArgs
            {
                IdxesUpdateMappings = new (),
                LocalDevicePathsMap = _localDevicePathMacrosRetriever.LoadFromConfigFile()
            },
            ArgsBuilder = data =>
            {

                if (data.ArgFlagName == null)
                {
                    data.Args.IdxesUpdateMappings.AddRange(
                        _idxesFilterParser.ParseIdxesUpdateMapping(data.ArgItem));
                }
                else
                {
                    _consoleArgsParser.HandleArgs(
                        new ConsoleArgsParseHandlerOpts<ProgramArgs>
                        {
                            Data = data,
                            ThrowOnUnknownFlag = true,
                            FlagHandlersArr = [
                                _consoleArgsParser.ArgsFlagOpts(data, [WORK_DIR],
                                    data => data.Args.WorkDir = data.ArgFlagValue?.SingleOrDefault()!),
                                _consoleArgsParser.ArgsFlagOpts(data, [SRC_FROM_SECTIONS],
                                    data => {
                                        data.Args.SrcFromSections = true;
                                        data.Args.SrcSectionRank = data.ArgFlagValue!.SingleOrDefault();
                                    }),
                                _consoleArgsParser.ArgsFlagOpts(data, [SRC_PATH],
                                    data => data.Args.SrcPath = data.ArgFlagValue?.SingleOrDefault()!),
                                _consoleArgsParser.ArgsFlagOpts(data, [DESTN_PATH],
                                    data => data.Args.DestnPath = data.ArgFlagValue?.SingleOrDefault()!),
                                _consoleArgsParser.ArgsFlagOpts(data, [OVERRIDDEN_DESTN_PATH],
                                    data => data.Args.OverriddenDestnPath = data.ArgFlagValue?.SingleOrDefault()!)]
                        });
                }
            }
        }).Args;

        public async Task<ProgramArgs> NormalizeArgsAsync(ProgramArgs src)
        {
            var pgArgs = new ProgramArgs(src);

            pgArgs.WorkDir = _textMacrosReplacer.NormalizePath(
                pgArgs.LocalDevicePathsMap,
                pgArgs.WorkDir,
                Environment.CurrentDirectory);

            pgArgs.SrcPath = _textMacrosReplacer.NormalizePath(
                pgArgs.LocalDevicePathsMap,
                pgArgs.SrcPath,
                pgArgs.WorkDir);

            if (pgArgs.OverriddenDestnPath != null)
            {
                pgArgs.OverriddenDestnPath = _textMacrosReplacer.NormalizePath(
                    pgArgs.LocalDevicePathsMap,
                    pgArgs.OverriddenDestnPath,
                    pgArgs.WorkDir);

                pgArgs.DestnPath = pgArgs.OverriddenDestnPath;
            }
            else
            {
                pgArgs.DestnPath = _textMacrosReplacer.NormalizePath(
                    pgArgs.LocalDevicePathsMap,
                    pgArgs.DestnPath,
                    _dataContainer.Data.TempPath ?? pgArgs.WorkDir);
            }

            return pgArgs;
        }

        private async Task<WorkArgs> GetWorkArgsAsync(ProgramArgs pgArgs)
        {
            var wka = new WorkArgs
            {
                Args = pgArgs,
            };

            wka.SrcNoteItemsTuple = await _existingDirPairsRetriever.GetNoteDirPairsAsync(pgArgs.SrcPath);

            wka.SrcNoteItemDirsPairTuplesList = wka.SrcNoteItemsTuple.DirsPairTuples.Where(
                tuple => tuple.NoteDirCat == NoteDirCategory.Item).ToList();

            wka.SrcNoteSectionDirsPairTuplesList = wka.SrcNoteItemsTuple.DirsPairTuples.Where(
                tuple => tuple.NoteDirCat == NoteDirCategory.Section).ToList();

            wka.DestnNoteItemsTuple = await _existingDirPairsRetriever.GetNoteDirPairsAsync(pgArgs.DestnPath);

            wka.DestnNoteItemDirsPairTuplesList = wka.DestnNoteItemsTuple.DirsPairTuples.Where(
                tuple => tuple.NoteDirCat == NoteDirCategory.Item).ToList();

            wka.DestnNoteSectionDirsPairTuplesList = wka.DestnNoteItemsTuple.DirsPairTuples.Where(
                tuple => tuple.NoteDirCat == NoteDirCategory.Section).ToList();

            if (wka.SrcNoteItemsTuple.FileDirsPairTuples.Any() || wka.DestnNoteItemsTuple.FileDirsPairTuples.Any())
            {
                throw new InvalidOperationException(
                    "Detected file dir pairs in this folder and this would make things too ambigous");
            }

            if (wka.SrcNoteItemsTuple.DirsPairTuples.Any(
                tuple => tuple.FullDirName == null) || wka.DestnNoteItemsTuple.DirsPairTuples.Any(
                tuple => tuple.FullDirName == null))
            {
                throw new InvalidOperationException(
                    "Detected invalid dir pairs in this folder");
            }

            return wka;
        }

        private void GetResultMap(WorkArgs wka)
        {
            var srcIdxesUpdaterOpts = GetIdxesUpdaterOpts(
                wka.SrcNoteItemDirsPairTuplesList,
                wka.SrcNoteSectionDirsPairTuplesList,
                wka.Args.SrcFromSections,
                wka.Args.SrcSectionRank,
                out var srcDirNameIdxes);

            var trgIdxesUpdaterOpts = GetIdxesUpdaterOpts(
                wka.DestnNoteItemDirsPairTuplesList,
                wka.DestnNoteSectionDirsPairTuplesList,
                wka.Args.SrcFromSections,
                wka.Args.SrcSectionRank,
                out var trgDirNameIdxes);

            var idxesUpdateMappings = wka.Args.IdxesUpdateMappings.ToArray();

            var noteDirsPairTuplesList = GetNoteDirsPairTuplesList(
                wka.SrcNoteItemDirsPairTuplesList,
                wka.SrcNoteSectionDirsPairTuplesList,
                wka.Args.SrcFromSections,
                srcDirNameIdxes);

            wka.ResultMap = _idxesUpdater.UpdateIdxes(
                srcIdxesUpdaterOpts,
                trgIdxesUpdaterOpts,
                idxesUpdateMappings).ToDictionary(
                    kvp => kvp.Value, kvp => noteDirsPairTuplesList.Single(
                        tuple => tuple.NoteDirIdx == kvp.Key));
        }

        private IdxesUpdaterOpts GetIdxesUpdaterOpts(
            List<DirsPairTuple> noteItemsDirsPairTuplesList,
            List<DirsPairTuple> noteSectionsDirsPairTuplesList,
            bool? updateSections,
            string? sectionRank,
            out NoteDirsPairConfig.IDirNameIdxesT dirNameIdxes)
        {
            dirNameIdxes = updateSections switch
            {
                true => sectionRank.IfNotNull(
                    sectionRankStr => _noteDirsPairCfg.GetNoteSectionDirNameIdxesMap()[sectionRankStr!],
                    () => _noteDirsPairCfg.GetNoteSectionDirNameIdxes()),
                _ => _noteDirsPairCfg.GetNoteDirNameIdxes()
            };

            var idxesUpdaterOpts = _idxesUpdater.NormalizeOpts(
                new IdxesUpdaterOpts
                {
                    IncIdx = dirNameIdxes.IncIdx ?? true,
                    MinIdx = dirNameIdxes.MinIdx ?? NextNoteIdxRetriever.DF_MIN_VALUE,
                    MaxIdx = dirNameIdxes.MaxIdx ?? NextNoteIdxRetriever.DF_MAX_VALUE,
                });

            var noteDirsPairTuplesList = GetNoteDirsPairTuplesList(
                noteItemsDirsPairTuplesList,
                noteSectionsDirsPairTuplesList,
                updateSections,
                dirNameIdxes);

            idxesUpdaterOpts.PrevIdxes = noteDirsPairTuplesList.Select(
                tuple => tuple.NoteDirIdx).ToArray();

            return idxesUpdaterOpts;
        }

        private List<DirsPairTuple> GetNoteDirsPairTuplesList(
            List<DirsPairTuple> noteItemsDirsPairTuplesList,
            List<DirsPairTuple> noteSectionsDirsPairTuplesList,
            bool? updateSections,
            NoteDirsPairConfig.IDirNameIdxesT dirNameIdxes) => updateSections switch
            {
                true => noteSectionsDirsPairTuplesList.Where(
                    tuple => tuple.NoteDirIdx >= (
                    dirNameIdxes.MinIdx ?? NextNoteIdxRetriever.DF_MIN_VALUE) && (
                    tuple.NoteDirIdx <= (dirNameIdxes.MaxIdx ?? NextNoteIdxRetriever.DF_MAX_VALUE))).ToList(),
                _ => noteItemsDirsPairTuplesList
            };

        private void GetLoopWorkArgsItemsList(WorkArgs wka)
        {
            wka.LoopWorkArgsItemsList = wka.ResultMap.Select(
                (kvp) => CreateLoopWorkArgsItem(
                    kvp.Value, kvp.Key,
                    wka.Args.SrcFromSections)).ToList();
        }

        private LoopWorkArgsItem CreateLoopWorkArgsItem(
            DirsPairTuple dirsPairTuple,
            int newIdx,
            bool? srcFromSections)
        {
            var loopWka = new LoopWorkArgsItem
            {
                NewIdx = newIdx,
                FullDirNamePart = dirsPairTuple.FullDirNamePart,
                ShortDirName = dirsPairTuple.ShortDirName,
                FullDirName = dirsPairTuple.FullDirName
            };

            loopWka.NewShortDirName = GetNoteDirNameMainPfx(srcFromSections) + loopWka.NewIdx;

            loopWka.NewFullDirName = string.Join(
                GetNoteDirNameMainPfx(srcFromSections), loopWka.NewIdx,
                GetNoteDirNameJoinStr(srcFromSections),
                loopWka.FullDirNamePart);

            return loopWka;
        }

        private string GetNoteDirNameJoinStr(
            bool? updateSections) => updateSections switch
            {
                true => _noteDirsPairCfg.DirNames.NoteSectionsPfxes.JoinStr,
                _ => _noteDirsPairCfg.DirNames.NoteItemsPfxes.JoinStr
            };

        private string GetNoteDirNameMainPfx(
            bool? updateSections) => updateSections switch
            {
                true => _noteDirsPairCfg.DirNames.NoteSectionsPfxes.MainPfx,
                _ => _noteDirsPairCfg.DirNames.NoteItemsPfxes.MainPfx
            };

        public class WorkArgs
        {
            public ProgramArgs Args { get; set; }
            public NoteItemsTupleCore SrcNoteItemsTuple { get; set; }
            public List<DirsPairTuple> SrcNoteItemDirsPairTuplesList { get; set; }
            public List<DirsPairTuple> SrcNoteSectionDirsPairTuplesList { get; set; }
            public NoteItemsTupleCore DestnNoteItemsTuple { get; set; }
            public List<DirsPairTuple> DestnNoteItemDirsPairTuplesList { get; set; }
            public List<DirsPairTuple> DestnNoteSectionDirsPairTuplesList { get; set; }
            public Dictionary<int, DirsPairTuple> ResultMap { get; set; }
            public List<LoopWorkArgsItem> LoopWorkArgsItemsList { get; set; }
        }

        public class LoopWorkArgsItem
        {
            public int NewIdx { get; set; }
            public string FullDirNamePart { get; set; }
            public string ShortDirName { get; set; }
            public string FullDirName { get; set; }
            public string NewShortDirName { get; set; }
            public string NewFullDirName { get; set; }
        }
    }
}
