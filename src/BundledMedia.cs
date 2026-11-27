namespace Stillform { internal static class BundledMedia {
  internal const string Version = "jupiter-v1";
  internal sealed class Entry { internal readonly string Path,Resource,Sha256; internal readonly long Length; internal Entry(string path,string resource,long length,string sha){Path=path;Resource=resource;Length=length;Sha256=sha;} }
  internal static readonly Entry[] Files = new[]{
   new Entry("themes/catalog.json","starter.themes.catalog.json",308L,"A23B97D47C0A9F7BC8AEAF23CF3209F64F49D89B2AB6A7940CFC9E691DACC7B1"),
   new Entry("themes/jupiter/live.mp4","starter.themes.jupiter.live.mp4",11554736L,"D61E0D8D0BD204938BCD52DE1FA3B6CC4727A9B0FD100985B9045FF19B815D36"),
   new Entry("themes/jupiter/still.png","starter.themes.jupiter.still.png",3244150L,"5C99577648E1A3EB9FEAB379BBD17AF18DA9AF8292B7217C51069337D479D908"),
   new Entry("themes/jupiter/thumb.jpg","starter.themes.jupiter.thumb.jpg",10104L,"DA64DFF292E0A2AB47415317A97610BC45B52D70C9A911BC383742749F0343BD"),
   new Entry("themes/playback-levels.mp4","starter.themes.playback-levels.mp4",4046L,"A2987692883D4E78CDF326006134D88888E73DB6744F0C03AA17FF70E2CD2869"),
   new Entry("notices/Credits.txt","starter.notices.Credits.txt",292L,"C4B73D489471613D57A919371393EAF4DF770C5919BFA69FC5F3568C90BCD46B"),
   new Entry("notices/Audiowide-OFL.txt","starter.notices.Audiowide-OFL.txt",4430L,"4FE01B13FFB41FAA8F030D84843A95DAB32792DFEECA7C072ABBFD3F4D6896AD"),
   new Entry("notices/CinzelDecorative-OFL.txt","starter.notices.CinzelDecorative-OFL.txt",4393L,"1E5D6660366DDCFCA4F2FC10E2ACFBA9FA4D97D40AEC80D7DBFD41D730A420AE"),
   new Entry("notices/Lobster-OFL.txt","starter.notices.Lobster-OFL.txt",4430L,"88AECE7D90F2BB7049719F11619A560AF22AF3451AF141F12AA4F46BB157A99B"),
  };
 } }
