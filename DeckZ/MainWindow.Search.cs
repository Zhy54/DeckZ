using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DeckZ
{
    /// <summary>
 /// Search functionality partial class for MainWindow
 /// </summary>
    public sealed partial class MainWindow
    {
 List<GridViewTile> AllItems = new List<GridViewTile>();
        private sealed record SearchSuggestion(GridViewTile Tile)
        {
            public string Label => Tile.DisplayText ?? "";
            public override string ToString() => Label;
        }

 private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        => CollectSearchItems();

        private void CollectSearchItems()
 {
      AllItems.Clear();

            // Retrieve all the items in DeckZ
    foreach (UserControl gridViewItem in ItemsGridView.Items)
            {
         if (gridViewItem is GridViewTile)
                {
            GridViewTile gridViewTile = gridViewItem as GridViewTile;
  AllItems.Add(gridViewTile);
      }
     else if (gridViewItem is GridViewTileGroup)
    {
                    GridViewTileGroup gridViewTileGroup = gridViewItem as GridViewTileGroup;
        foreach (GridViewTile tile in gridViewTileGroup.Items)
     {
       AllItems.Add(tile);
       }
    }
    }
    }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
            CollectSearchItems();
            sender.ItemsSource = AllItems.FindAll(tile =>
                    (tile.DisplayText ?? "").Contains(sender.Text ?? "", StringComparison.OrdinalIgnoreCase))
                .ConvertAll(tile => new SearchSuggestion(tile));
        }

        private void SearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
        {
            if (args.SelectedItem is SearchSuggestion suggestion) sender.Text = suggestion.Label;
        }

   private async void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
     {
        if (args.ChosenSuggestion is SearchSuggestion chosen)
        {
            CollectSearchItems();
            if (AllItems.Contains(chosen.Tile)) await chosen.Tile.StartAssociatedProcess();
            sender.Text = "";
            return;
        }
        string query = sender.Text?.Trim();
   
   // If query is empty, do nothing
     if (string.IsNullOrWhiteSpace(query))
   {
             return;
            }

            // Check if the query is a URL
     bool hide = HideAfterLaunch();
     if (query.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || 
                query.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
    query.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
            
      // Add https:// if it starts with www.
 if (query.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
          {
   query = "https://" + query;
       }
       
      try
        {
              // Open URL in default browser
     ProcessStartInfo processStartInfo = new ProcessStartInfo 
           { 
     FileName = query, 
              UseShellExecute = true 
      };
            Process.Start(processStartInfo);
        
     // Clear search box
        sender.Text = "";
        
            MinimizeAfterItemLaunch(hide);
      
         return;
        }
       catch (Exception ex)
        {
   System.Diagnostics.Debug.WriteLine($"Error opening URL: {ex.Message}");
           
        // Show error message
    var dialog = new ContentDialog
        {
      Title = LocalizationManager.GetString("Error"),
     Content = LocalizationManager.FormatSearchMessage("Search_OpenUrlError", query, ex.Message),
        CloseButtonText = LocalizationManager.GetString("ButtonOK"),
  XamlRoot = this.Content.XamlRoot
      };
         await dialog.ShowAsync();
      
       return;
     }
            }

  // Check if the query is a file or folder path
            bool isPath = false;
    bool pathExists = false;
    
            // Check for absolute paths (C:\, D:\, \\server\share, etc.)
         if (query.Length >= 2)
      {
          // Windows drive letter path (C:\, D:\, etc.)
if (char.IsLetter(query[0]) && query[1] == ':')
     {
  isPath = true;
  }
       // UNC network path (\\server\share)
 else if (query.StartsWith("\\\\"))
     {
    isPath = true;
  }
        }

      // If it looks like a path, try to open it directly
       if (isPath)
{
 try
          {
          // Check if file exists
      if (System.IO.File.Exists(query))
   {
    pathExists = true;
             // Open file
      ProcessStartInfo processStartInfo = new ProcessStartInfo 
           { 
       FileName = query, 
      UseShellExecute = true 
       };
         Process.Start(processStartInfo);
    
      // Clear search box
    sender.Text = "";
       
            MinimizeAfterItemLaunch(hide);

        return;
}
       // Check if directory exists
   else if (System.IO.Directory.Exists(query))
   {
     pathExists = true;
      // Open folder
           ProcessStartInfo processStartInfo = new ProcessStartInfo 
  { 
        FileName = "explorer.exe", 
   UseShellExecute = true, 
            Arguments = $"\"{query}\"" 
            };
    Process.Start(processStartInfo);
   
     // Clear search box
        sender.Text = "";
    
            MinimizeAfterItemLaunch(hide);
     
     return;
  }
          }
    catch (Exception ex)
          {
     System.Diagnostics.Debug.WriteLine($"Error opening path: {ex.Message}");
            
// Show error message
        var dialog = new ContentDialog
          {
            Title = LocalizationManager.GetString("Error"),
 Content = LocalizationManager.FormatSearchMessage("Search_OpenPathError", query, ex.Message),
      CloseButtonText = LocalizationManager.GetString("ButtonOK"),
              XamlRoot = this.Content.XamlRoot
 };
 await dialog.ShowAsync();
    
      return;
}
         
  // If path format but doesn't exist, show error
      if (!pathExists)
     {
         var dialog = new ContentDialog
  {
    Title = LocalizationManager.GetString("PathNotFound"),
      Content = LocalizationManager.FormatSearchMessage("Search_PathNotFoundMessage", query),
    CloseButtonText = LocalizationManager.GetString("ButtonOK"),
            XamlRoot = this.Content.XamlRoot
        };
   await dialog.ShowAsync();
 
         return;
     }
        }

        CollectSearchItems();
        var match = AllItems.Find(tile => (tile.DisplayText ?? "").Contains(query, StringComparison.OrdinalIgnoreCase));
        if (match != null)
        {
            await match.StartAssociatedProcess();
            sender.Text = "";
        }
        }
    }
}
