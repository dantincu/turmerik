using System.Collections.ObjectModel;
using Turmerik.Core.Helpers;

namespace Turmerik.Utility.BlazorServerApp.Services.FetchMultipleLinks
{
    public interface IFetchMultipleLinksData
    {
        bool IsSetUp { get; }
        int CurrentItemIdx { get; }
        int ItemsCount { get; }
    }

    /// <summary>
    /// Working state of an item in FetchMultipleLinksMain (fetched titles, redirected URL,
    /// edited fields, generated script outputs), saved in the item's items/&lt;idx&gt;.json file
    /// as it changes, so it survives a page refresh. Kept apart from the item's own fields,
    /// which only the explicit Save writes. Immutable, so Immtbl and Mtbl items can share it.
    /// </summary>
    public record FetchLinkItemState
    {
        public string Url { get; init; } = "";
        public bool TitleFetched { get; init; }
        public string? Title { get; init; }
        public string? RedirectedTitle { get; init; }
        public string? RedirectedUrl { get; init; }
        public string? TimeStampStr { get; init; }
        public string? UrlText { get; init; }

        /// <summary>
        /// Plain text of the generated script outputs, by script index. For reference only:
        /// on restore the outputs are regenerated from the fields above (that also restores
        /// their formatting).
        /// </summary>
        public List<string>? Scripts { get; init; }
    }

    public interface IFetchLinkDataItemCore
    {
        int ItemIdx { get; }
        string Url { get; }
        string? Title { get; }
        string? MdLink { get; }
        string? UrlText { get; }
        string? TimeStampStr { get; }
    }

    public interface IFetchLinkDataTextItem : IFetchLinkDataItemCore { }

    public interface IFetchLinkDataUrlItem : IFetchLinkDataItemCore
    {
        DateTime? LastLoadedAt { get; }
        DateTime? LastVisitedAt { get; }
        IEnumerable<string>? GetScripts();
        FetchLinkItemState? State { get; }
    }

    public static class FetchMultipleLinksData
    {
        public static FetchMultipleLinksDataImmtbl ToImmtbl(this IFetchMultipleLinksData src) => new(src);
        public static FetchMultipleLinksDataMtbl ToMtbl(this IFetchMultipleLinksData src) => new(src);
    }

    public class FetchMultipleLinksDataImmtbl : IFetchMultipleLinksData
    {
        public FetchMultipleLinksDataImmtbl(IFetchMultipleLinksData src)
        {
            IsSetUp = src.IsSetUp;
            CurrentItemIdx = src.CurrentItemIdx;
            ItemsCount = src.ItemsCount;
        }

        public bool IsSetUp { get; init; }
        public int CurrentItemIdx { get; init; }
        public int ItemsCount { get; init; }
    }

    public class FetchMultipleLinksDataMtbl : IFetchMultipleLinksData
    {
        public FetchMultipleLinksDataMtbl() { }

        public FetchMultipleLinksDataMtbl(IFetchMultipleLinksData src)
        {
            IsSetUp = src.IsSetUp;
            CurrentItemIdx = src.CurrentItemIdx;
            ItemsCount = src.ItemsCount;
        }

        public bool IsSetUp { get; set; }
        public int CurrentItemIdx { get; set; }
        public int ItemsCount { get; set; }
    }

    public class FetchLinkDataItemCoreImmtbl : IFetchLinkDataItemCore
    {
        public FetchLinkDataItemCoreImmtbl(IFetchLinkDataItemCore src)
        {
            ItemIdx = src.ItemIdx;
            Url = src.Url;
            Title = src.Title;
            MdLink = src.MdLink;
            UrlText = src.UrlText;
            TimeStampStr = src.TimeStampStr;
        }

        public int ItemIdx { get; init; }
        public string Url { get; } = "";
        public string? Title { get; }
        public string? MdLink { get; }
        public string? UrlText { get; }
        public string? TimeStampStr { get; }
    }

    public class FetchLinkDataItemCoreMtbl : IFetchLinkDataItemCore
    {
        public FetchLinkDataItemCoreMtbl() { }

        public FetchLinkDataItemCoreMtbl(IFetchLinkDataItemCore src)
        {
            ItemIdx = src.ItemIdx;
            Url = src.Url;
            Title = src.Title;
            MdLink = src.MdLink;
            UrlText = src.UrlText;
            TimeStampStr = src.TimeStampStr;
        }

        public int ItemIdx { get; set; }
        public string Url { get; set; } = "";
        public string? Title { get; set; }
        public string? MdLink { get; set; }
        public string? UrlText { get; set; }
        public string? TimeStampStr { get; set; }
    }

    public class FetchLinkDataTextItemMtbl : FetchLinkDataItemCoreMtbl, IFetchLinkDataTextItem
    {
        public FetchLinkDataTextItemMtbl() { }
        public FetchLinkDataTextItemMtbl(IFetchLinkDataTextItem src) : base(src) { }
    }

    public class FetchLinkDataUrlItemImmtbl : FetchLinkDataItemCoreImmtbl, IFetchLinkDataUrlItem
    {
        public FetchLinkDataUrlItemImmtbl(IFetchLinkDataUrlItem src) : base(src)
        {
            LastLoadedAt = src.LastLoadedAt;
            LastVisitedAt = src.LastVisitedAt;
            Scripts = src.GetScripts()?.RdnlC();
            State = src.State;
        }

        public DateTime? LastLoadedAt { get; init; }
        public DateTime? LastVisitedAt { get; init; }
        public ReadOnlyCollection<string>? Scripts { get; init; }
        public IEnumerable<string>? GetScripts() => Scripts;
        public FetchLinkItemState? State { get; init; }
    }

    public class FetchLinkDataUrlItemMtbl : FetchLinkDataItemCoreMtbl, IFetchLinkDataUrlItem
    {
        public FetchLinkDataUrlItemMtbl() { }

        public FetchLinkDataUrlItemMtbl(IFetchLinkDataUrlItem src) : base(src)
        {
            LastLoadedAt = src.LastLoadedAt;
            LastVisitedAt = src.LastVisitedAt;
            Scripts = src.GetScripts()?.ToList();
            State = src.State;
        }

        public DateTime? LastLoadedAt { get; set; }
        public DateTime? LastVisitedAt { get; set; }
        public List<string>? Scripts { get; set; }
        public IEnumerable<string>? GetScripts() => Scripts;
        public FetchLinkItemState? State { get; set; }
    }
}
