using System.Windows;
using System.Windows.Controls;
using SmartLightingSimulator.Models;

namespace SmartLightingSimulator.Dialogs;

public partial class ActionEditorDialog : Window
{
    public ActionItem? Action { get; private set; }
    private readonly List<Bulb> _bulbs;

    public ActionEditorDialog(List<Bulb> bulbs)
    {
        InitializeComponent();
        _bulbs = bulbs;
        TargetBulbComboBox.ItemsSource = _bulbs;
        if (_bulbs.Count > 0)
        {
            TargetBulbComboBox.SelectedIndex = 0;
        }
    }

    private void ActionTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ActionTypeComboBox.SelectedItem is ComboBoxItem selectedItem)
        {
            var tag = selectedItem.Tag?.ToString() ?? "";
            if (ParameterGrid != null && ParameterLabel != null && ParameterSlider != null)
            {
                if (tag == "SetBrightness")
                {
                    ParameterGrid.Visibility = Visibility.Visible;
                    ParameterLabel.Text = "亮度 (0-100%)";
                    ParameterSlider.Minimum = 0;
                    ParameterSlider.Maximum = 100;
                    ParameterSlider.Value = 50;
                }
                else if (tag == "SetColorTemperature")
                {
                    ParameterGrid.Visibility = Visibility.Visible;
                    ParameterLabel.Text = "色温 (2700-6500K)";
                    ParameterSlider.Minimum = 2700;
                    ParameterSlider.Maximum = 6500;
                    ParameterSlider.Value = 4000;
                }
                else
                {
                    ParameterGrid.Visibility = Visibility.Collapsed;
                }
            }
        }
    }

    private void ParameterSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ParameterValueText != null && ActionTypeComboBox != null)
        {
            var tag = (ActionTypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
            var unit = tag == "SetColorTemperature" ? "K" : "%";
            ParameterValueText.Text = $"{(int)e.NewValue}{unit}";
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (ActionTypeComboBox.SelectedItem is ComboBoxItem selectedItem &&
            TargetBulbComboBox.SelectedItem is Bulb selectedBulb)
        {
            var actionType = selectedItem.Tag?.ToString() ?? "";
            object? parameter = null;

            if (ParameterGrid.Visibility == Visibility.Visible)
            {
                parameter = (int)ParameterSlider.Value;
            }

            Action = new ActionItem
            {
                ActionType = actionType,
                TargetDeviceId = selectedBulb.Id,
                TargetDeviceName = selectedBulb.Name,
                Parameter = parameter,
                ParameterDisplay = parameter?.ToString() ?? ""
            };

            DialogResult = true;
            Close();
        }
        else
        {
            MessageBox.Show("请选择动作类型和目标灯泡", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
