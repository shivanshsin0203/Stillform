using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Stillform {
 internal sealed partial class Studio {
  sealed class WallpaperCard {
   public Theme Theme {get;private set;}
   public ImageSource Thumbnail {get;private set;}
   public WallpaperCard(Theme theme){
    Theme=theme;
    Thumbnail=Catalog.Image(theme.Asset("thumb.jpg"),360);
   }
  }
  WallpaperCard[] library;
  ScrollViewer shelf;
  bool compact,expanded,browsing,syncingCollection;
  string currentGroup="All";
  sealed class Collection {
   public string Name {get;set;}
   public int Count {get;set;}
   public string Symbol {get;set;}
  }
  static string GroupSymbol(string name){
   switch(name){
    case "Planets":return "\uE909"; case "Cars":return "\uE804";
    case "Sports":return "\uE734"; case "Games":return "\uE7FC";
    case "Sci-fi":return "\uE7C1"; default:return "\uE790";
   }
  }

  [DllImport("dwmapi")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
  void SetUpGallery(){
   var screen=Shell.PrimaryDisplayBounds();
   var area=SystemParameters.WorkArea;
   win.Width=Math.Min(win.Width,area.Width-16);win.Height=Math.Min(win.Height,area.Height-16);
   Ui<Grid>("Artboard").Height=1536.0*screen.Height/screen.Width;
   Ui<TextBlock>("DisplayInfo").Text="Primary display   ·   "+screen.Width+" × "+screen.Height;
   win.SourceInitialized+=delegate{
    if(SystemParameters.HighContrast)return;
    var handle=new WindowInteropHelper(win).Handle;
    int dark=1,caption=0x191B19,text=0xECF1F4;
    DwmSetWindowAttribute(handle,20,ref dark,4);
    DwmSetWindowAttribute(handle,35,ref caption,4);
    DwmSetWindowAttribute(handle,36,ref text,4);
   };
   var hero=Ui<Grid>("HeroSurface");
   hero.SizeChanged+=delegate{hero.Clip=new RectangleGeometry(new Rect(hero.RenderSize),12,12);};
   var cards=Ui<ListBox>("Cards");
   cards.SelectionChanged+=delegate{
    var card=cards.SelectedItem as WallpaperCard;
    if(card!=null)SelectWallpaper(card.Theme);
   };
   cards.Loaded+=delegate{
    var viewer=FindScrollViewer(cards);
    if(viewer==null||viewer==shelf)return;
    if(shelf!=null)shelf.ScrollChanged-=ShelfChanged;
    shelf=viewer;shelf.ScrollChanged+=ShelfChanged;UpdateArrows();
   };
   cards.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
    if(shelf==null)return;
    double target=Math.Min(shelf.ScrollableWidth,Math.Max(0,shelf.HorizontalOffset-e.Delta));
    if(Math.Abs(target-shelf.HorizontalOffset)<1)return;
    shelf.ScrollToHorizontalOffset(target);e.Handled=true;
   };
   Ui<Button>("Previous").Click+=delegate{ScrollShelf(-1);};Ui<Button>("Next").Click+=delegate{ScrollShelf(1);};
   Ui<Button>("Expand").Click+=delegate{ExpandPreview(true);};Ui<Button>("Back").Click+=delegate{ExpandPreview(false);};
   win.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(expanded&&e.Key==Key.Escape){ExpandPreview(false);e.Handled=true;}};
   Ui<Button>("Adjust").Click+=delegate{Ui<Border>("Editor").BringIntoView();Ui<RadioButton>("Still").Focus();};
   win.SizeChanged+=delegate{LayoutStudio(win.ActualWidth);};
   LayoutStudio(win.Width);
   // Open the full library with a scene from each collection within reach.
   var opening=new[]{"rings-of-saturn","itachi-sharingan-red-moon","lamborghini-countach","rainy-city-landscape"};
   var featured=opening.Select(id=>items.FirstOrDefault(t=>t.Id==id)).Where(t=>t!=null);
   library=featured.Concat(items).Distinct().Select(t=>new WallpaperCard(t)).ToArray();
   cards.ItemsSource=library;cards.SelectedIndex=0;
   var collections=items.GroupBy(t=>t.Group).OrderBy(g=>g.Key).Select(g=>new Collection{Name=g.Key,Count=g.Count(),Symbol=GroupSymbol(g.Key)}).ToArray();
   var filters=Ui<ListBox>("Categories");
   filters.ItemsSource=collections;
   var small=Ui<ComboBox>("SmallCategories");
   foreach(var name in new[]{"All"}.Concat(collections.Select(g=>g.Name)))small.Items.Add(new ComboBoxItem{Content=name});
   small.SelectedIndex=0;
   filters.SelectionChanged+=delegate{
    var group=filters.SelectedItem as Collection;
    if(!syncingCollection&&group!=null)Browse(group.Name,true);
   };
   small.SelectionChanged+=delegate{
    var choice=small.SelectedItem as ComboBoxItem;
    if(!syncingCollection&&choice!=null)Browse((string)choice.Content,true);
   };
   Ui<Button>("StudioNav").Click+=delegate{ShowStudio();};
   Ui<Button>("MobileStudio").Click+=delegate{ShowStudio();};
   foreach(var id in new[]{"LibraryNav","MobileLibrary","SeeAll"})
    Ui<Button>(id).Click+=delegate{Browse("All",true);};
   Ui<TextBox>("Search").TextChanged+=delegate{if(!syncingCollection)FilterLibrary();};
   Ui<Button>("ClearSearch").Click+=delegate{Browse("All",true);Ui<TextBox>("Search").Focus();};
   var results=Ui<ListBox>("Results");
   results.Resources["CardSpacing"]=new Thickness(0,1,12,12);
   results.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler(delegate(object sender,ScrollChangedEventArgs e){
    if(e.ViewportWidthChange==0||e.ViewportWidth<1)return;
    double width=e.ViewportWidth;
    int columns=Math.Max(1,(int)Math.Floor((width+8)/188));
    double tile=Math.Max(1,Math.Floor(width/columns)-13);
    results.Resources["CardWidth"]=tile;results.Resources["ArtHeight"]=Math.Round((tile-6)*9.0/16);
   }));
   results.PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
    var container=ItemsControl.ContainerFromElement(results,e.OriginalSource as DependencyObject) as ListBoxItem;
    if(container!=null){ChooseResult(container.Content as WallpaperCard);e.Handled=true;}
   };
   results.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.Key==Key.Enter||e.Key==Key.Space){ChooseResult(results.SelectedItem as WallpaperCard);e.Handled=true;}
   };
   win.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){
     if(expanded)ExpandPreview(false);
     if(!browsing)Browse("All",true);
     Ui<TextBox>("Search").Focus();Ui<TextBox>("Search").SelectAll();e.Handled=true;
    }else if(browsing&&e.Key==Key.Escape){ShowStudio();e.Handled=true;}
   };
   Ui<Button>("CurrentDesktop").Click+=delegate{EditDesktop();};
   ShowStudio();RefreshCurrent();
  }
  void Browse(string group,bool resetSearch){
   if(expanded)ExpandPreview(false);
   browsing=true;currentGroup=group;
   syncingCollection=true;
   try{
    if(resetSearch)Ui<TextBox>("Search").Clear();
    var list=Ui<ListBox>("Categories");
    list.SelectedItem=list.Items.Cast<Collection>().FirstOrDefault(c=>c.Name==group);
    var combo=Ui<ComboBox>("SmallCategories");
    combo.SelectedItem=combo.Items.Cast<ComboBoxItem>().First(c=>(string)c.Content==group);
   }finally{syncingCollection=false;}
   Ui<ScrollViewer>("PageScroll").Visibility=Visibility.Collapsed;
   Ui<Grid>("BrowserPage").Visibility=Visibility.Visible;
   Ui<TextBlock>("PageTitle").Text=group=="All"?"All wallpapers":group;
   Ui<Button>("StudioNav").Tag=null;Ui<Button>("LibraryNav").Tag=group=="All"?"current":null;
   Ui<Button>("Adjust").Visibility=Visibility.Collapsed;
   StopPreview();FilterLibrary();
  }
  void FilterLibrary(){
   var query=Ui<TextBox>("Search").Text.Trim();
   Ui<TextBlock>("SearchHint").Visibility=Ui<TextBox>("Search").Text.Length==0?Visibility.Visible:Visibility.Collapsed;
   var choices=library.Where(card=>(currentGroup=="All"||card.Theme.Group==currentGroup)
    &&(card.Theme.Title.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||card.Theme.Group.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
   var results=Ui<ListBox>("Results");
   results.ItemsSource=choices;
   results.SelectedItem=choices.FirstOrDefault(card=>card.Theme==selected)??choices.FirstOrDefault();
   var scroller=FindScrollViewer(results);if(scroller!=null)scroller.ScrollToTop();
   Ui<TextBlock>("LibraryCount").Text=choices.Length+(choices.Length==1?" wallpaper":" wallpapers");
   Ui<StackPanel>("EmptyResults").Visibility=choices.Length==0?Visibility.Visible:Visibility.Collapsed;
  }
  void ChooseResult(WallpaperCard card){
   if(card==null)return;
   Ui<ListBox>("Cards").SelectedItem=card;ShowStudio();
   Ui<Button>("Expand").Focus();
  }
  void ShowStudio(){
   bool returning=browsing;browsing=false;
   var filters=Ui<ListBox>("Categories");filters.SelectedIndex=-1;
   Ui<Grid>("BrowserPage").Visibility=Visibility.Collapsed;
   Ui<ScrollViewer>("PageScroll").Visibility=Visibility.Visible;
   Ui<ScrollViewer>("PageScroll").ScrollToTop();
   Ui<TextBlock>("PageTitle").Text="Desktop studio";
   Ui<Button>("StudioNav").Tag="current";Ui<Button>("LibraryNav").Tag=null;
   Ui<Button>("Adjust").Visibility=compact?Visibility.Visible:Visibility.Collapsed;
   if(returning)PreviewMode();
   win.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(ShowSelectedCard));
  }
  void SelectWallpaper(Theme theme){
   if(theme==selected)return;
   selected=theme;
   LoadPreviewPoster();
   Ui<TextBlock>("SceneName").Text=theme.Title;Ui<TextBlock>("ExpandedTitle").Text=theme.Title;
   Ui<TextBlock>("SceneGroup").Text=theme.Group.ToUpperInvariant()+"   /   "+theme.Width+" × "+theme.Height;
   var source=Ui<Button>("Source");
   source.Content=new Uri(theme.Page).Host=="svs.gsfc.nasa.gov"?"NASA ↗":"MotionBGs ↗";
   source.ToolTip=theme.Credit+"  ·  "+new Uri(theme.Page).Host;
   System.Windows.Automation.AutomationProperties.SetName(source,"Original source for "+theme.Title+". "+theme.Credit);
   PreviewMode();
  }
  void LoadPreviewPoster(){
   int width=expanded?Math.Min(selected.Width,Shell.PrimaryDisplayBounds().Width):Math.Min(selected.Width,1600);
   Ui<Image>("Poster").Source=Catalog.Image(selected.PosterPath,width);
  }
  void ShowSelectedCard(){
   if(shelf==null||!shelf.IsVisible)return;
   var cards=Ui<ListBox>("Cards");
   var card=cards.ItemContainerGenerator.ContainerFromItem(cards.SelectedItem) as ListBoxItem;
   if(card==null||!card.IsArrangeValid)return;
   var left=card.TranslatePoint(new Point(),shelf).X;
   if(left<0)shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset+left);
   else if(left+card.ActualWidth>shelf.ViewportWidth)
    shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset+left+card.ActualWidth-shelf.ViewportWidth);
  }
  static ScrollViewer FindScrollViewer(DependencyObject parent){
   for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
    var child=VisualTreeHelper.GetChild(parent,i);
    var viewer=child as ScrollViewer??FindScrollViewer(child);
    if(viewer!=null)return viewer;
   }
   return null;
  }
  void ShelfChanged(object sender,ScrollChangedEventArgs e){
   UpdateArrows();
   if(e.ViewportWidthChange!=0)ShowSelectedCard();
  }
  void UpdateArrows(){
   Ui<Button>("Previous").IsEnabled=shelf.HorizontalOffset>1;
   Ui<Button>("Next").IsEnabled=shelf.HorizontalOffset+1<shelf.ScrollableWidth;
  }
  void ScrollShelf(int direction){
   if(shelf!=null)shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset+direction*Math.Max(198,shelf.ViewportWidth-198));
  }
  void ExpandPreview(bool open){
   if(open==expanded)return;
   var viewport=Ui<Viewbox>("Viewport");
   var host=Ui<Grid>(open?"ExpandedSlot":"PreviewSlot");
   ((Grid)viewport.Parent).Children.Remove(viewport);
   expanded=open;viewport.MaxHeight=open?Double.PositiveInfinity:420;
   host.Children.Add(viewport);
   Ui<Grid>("StudioPage").Visibility=open?Visibility.Collapsed:Visibility.Visible;
   Ui<Grid>("ExpandedPage").Visibility=open?Visibility.Visible:Visibility.Collapsed;
   LoadPreviewPoster();PreviewMode();Ui<Button>(open?"Back":"Expand").Focus();
  }
  void LayoutStudio(double width){
   bool rail=width>=980;
   Ui<ColumnDefinition>("RailColumn").Width=new GridLength(rail?174:0);
   Ui<Border>("Rail").Visibility=rail?Visibility.Visible:Visibility.Collapsed;
   Ui<StackPanel>("MobileNav").Visibility=rail?Visibility.Collapsed:Visibility.Visible;
   Ui<StackPanel>("DisplayBlock").Visibility=rail?Visibility.Visible:Visibility.Collapsed;
   Ui<ComboBox>("SmallCategories").Visibility=rail?Visibility.Collapsed:Visibility.Visible;
   bool narrow=width<800;
   if(narrow==compact)return;
   compact=narrow;
   var editor=Ui<Border>("Editor");
   ((Panel)editor.Parent).Children.Remove(editor);
   if(compact)Ui<StackPanel>("Body").Children.Insert(1,editor);else Ui<Grid>("Workspace").Children.Add(editor);
   editor.Margin=compact?new Thickness(0,14,0,0):new Thickness(16,0,0,0);
   Ui<ColumnDefinition>("SettingsColumn").Width=new GridLength(compact?0:268);
   Ui<Button>("Adjust").Visibility=compact&&!browsing?Visibility.Visible:Visibility.Collapsed;
  }
  void CheckGallery(){
   var cards=Ui<ListBox>("Cards");var results=Ui<ListBox>("Results");
   foreach(var group in new[]{"All"}.Concat(items.Select(t=>t.Group).Distinct())){
    Browse(group,true);
    int count=group=="All"?items.Length:items.Count(t=>t.Group==group);
    if(results.Items.Count!=count)throw new InvalidDataException("Incorrect collection size.");
   }
   Browse("All",true);
   foreach(var card in library){
    Ui<TextBox>("Search").Text=card.Theme.Title.ToUpperInvariant();
    if(!results.Items.Contains(card))throw new InvalidDataException("Library search missed "+card.Theme.Title);
    ChooseResult(card);
    if(browsing||selected!=card.Theme||cards.SelectedItem!=card||Ui<TextBlock>("SceneName").Text!=selected.Title)throw new InvalidDataException("Studio selection failed.");
    Browse("All",true);
   }
   Ui<TextBox>("Search").Text="no such wallpaper 0011";
   if(results.Items.Count!=0||Ui<StackPanel>("EmptyResults").Visibility!=Visibility.Visible)throw new InvalidDataException("Empty search failed.");
   Ui<Button>("ClearSearch").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(results.Items.Count!=items.Length)throw new InvalidDataException("Library reset failed.");
   ShowStudio();ExpandPreview(true);ExpandPreview(false);
   if(Ui<Viewbox>("Viewport").Parent!=Ui<Grid>("PreviewSlot"))throw new InvalidDataException("Preview did not return.");
   LayoutStudio(520);LayoutStudio(810);LayoutStudio(1100);
   if(Ui<Border>("Editor").Parent!=Ui<Grid>("Workspace"))throw new InvalidDataException("Appearance layout failed.");
  }
 }
}
