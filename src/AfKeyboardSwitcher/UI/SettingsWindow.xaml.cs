using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using AfKeyboardSwitcher.Core.Replacements;
using AfKeyboardSwitcher.Core.Settings;

namespace AfKeyboardSwitcher.UI;

public partial class SettingsWindow
{
    private readonly ObservableCollection<RuleRow> _rows;
    private readonly Action<AppSettings> _save;

    public SettingsWindow(AppSettings settings, Action<AppSettings> save)
    {
        InitializeComponent();

        _save = save;
        _rows = [.. settings.Replacements.Select(rule => new RuleRow { From = rule.From, To = rule.To })];
        RulesGrid.ItemsSource = _rows;
        IntervalSlider.Minimum = AppSettings.MinDoublePressIntervalMs;
        IntervalSlider.Maximum = AppSettings.MaxDoublePressIntervalMs;
        IntervalSlider.Value = settings.DoublePressIntervalMs;
        AutostartBox.IsChecked = Autostart.IsEnabled;
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var row = new RuleRow();
        _rows.Add(row);
        RulesGrid.SelectedItem = row;
        RulesGrid.ScrollIntoView(row);
        RulesGrid.CurrentCell = new DataGridCellInfo(row, RulesGrid.Columns[0]);
        RulesGrid.Focus();
        RulesGrid.BeginEdit();
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        RulesGrid.CancelEdit(DataGridEditingUnit.Row);

        foreach (var row in RulesGrid.SelectedItems.OfType<RuleRow>().ToList())
        {
            _rows.Remove(row);
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        RulesGrid.CommitEdit(DataGridEditingUnit.Row, exitEditingMode: true);

        // Rows without the selected text are unfinished, they are not saved.
        var rules = _rows.Where(row => row.From != "").Select(row => new ReplacementRule(row.From, row.To)).ToList();

        if (rules.GroupBy(rule => rule.From).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
        {
            ErrorText.Text = $"The combination \"{duplicate.Key}\" is in the list more than once.";
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        Autostart.IsEnabled = AutostartBox.IsChecked == true;
        _save(new AppSettings { DoublePressIntervalMs = (int)IntervalSlider.Value, Replacements = rules });
        Close();
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private sealed class RuleRow
    {
        public string From { get; set; } = "";

        public string To { get; set; } = "";
    }
}
