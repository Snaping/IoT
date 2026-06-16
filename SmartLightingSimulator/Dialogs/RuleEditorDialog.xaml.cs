using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartLightingSimulator.Models;
using RuleEngineNS = SmartLightingSimulator.RuleEngine;

namespace SmartLightingSimulator.Dialogs;

public partial class RuleEditorDialog : Window
{
    public Rule? Rule { get; private set; }
    private readonly List<Bulb> _bulbs;
    private readonly List<SensorBase> _sensors;
    private readonly List<ActionItem> _actions = [];

    public RuleEditorDialog(Rule? rule, List<Bulb> bulbs, List<SensorBase> sensors)
    {
        InitializeComponent();
        _bulbs = bulbs;
        _sensors = sensors;
        Rule = rule;

        if (rule != null)
        {
            if (RuleNameTextBox != null) RuleNameTextBox.Text = rule.Name;
            if (ConditionTextBox != null) ConditionTextBox.Text = rule.ConditionExpression;
            if (IsEnabledCheckBox != null) IsEnabledCheckBox.IsChecked = rule.IsEnabled;

            foreach (var action in rule.Actions)
            {
                var bulb = _bulbs.FirstOrDefault(b => b.Id == action.TargetDeviceId);
                _actions.Add(new ActionItem
                {
                    ActionType = action.ActionType,
                    TargetDeviceId = action.TargetDeviceId,
                    TargetDeviceName = bulb?.Name ?? "未知设备",
                    Parameter = action.Parameter,
                    ParameterDisplay = action.Parameter?.ToString() ?? ""
                });
            }
            if (ActionsListBox != null) ActionsListBox.ItemsSource = _actions;
        }
        else
        {
            if (ActionsListBox != null) ActionsListBox.ItemsSource = _actions;
        }
    }

    private void TestExpression_Click(object sender, RoutedEventArgs e)
    {
        if (ConditionTextBox == null || TestResultTextBlock == null) return;
        var expression = ConditionTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(expression))
        {
            TestResultTextBlock.Text = "请输入表达式";
            TestResultTextBlock.Foreground = Brushes.Orange;
            return;
        }

        try
        {
            var env = new SimulationEnvironment();
            var testEngine = new RuleEngineNS.RuleEngine(_bulbs, _sensors, env, _ => { });
            if (testEngine.TestExpression(expression, out var error))
            {
                TestResultTextBlock.Text = "✓ 表达式语法正确";
                TestResultTextBlock.Foreground = Brushes.Green;
            }
            else
            {
                TestResultTextBlock.Text = $"✗ 表达式错误: {error}";
                TestResultTextBlock.Foreground = Brushes.Red;
            }
        }
        catch (Exception ex)
        {
            TestResultTextBlock.Text = $"✗ 解析错误: {ex.Message}";
            TestResultTextBlock.Foreground = Brushes.Red;
        }
    }

    private void AddAction_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ActionEditorDialog(_bulbs);
        if (dialog.ShowDialog() == true && dialog.Action != null)
        {
            _actions.Add(dialog.Action);
            if (ActionsListBox != null)
            {
                ActionsListBox.ItemsSource = null;
                ActionsListBox.ItemsSource = _actions;
            }
        }
    }

    private void RemoveAction_Click(object sender, RoutedEventArgs e)
    {
        if (ActionsListBox != null && ActionsListBox.SelectedItem is ActionItem selected)
        {
            _actions.Remove(selected);
            ActionsListBox.ItemsSource = null;
            ActionsListBox.ItemsSource = _actions;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (RuleNameTextBox == null || ConditionTextBox == null) return;
        var name = RuleNameTextBox.Text.Trim();
        var condition = ConditionTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("请输入规则名称", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(condition))
        {
            MessageBox.Show("请输入条件表达式", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_actions.Count == 0)
        {
            MessageBox.Show("请至少添加一个动作", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Rule = new Rule
        {
            Id = Rule?.Id ?? Guid.NewGuid().ToString(),
            Name = name,
            ConditionExpression = condition,
            IsEnabled = IsEnabledCheckBox?.IsChecked ?? true,
            Actions = _actions.Select(a => new RuleAction
            {
                ActionType = a.ActionType,
                TargetDeviceId = a.TargetDeviceId,
                Parameter = a.Parameter
            }).ToList()
        };

        DialogResult = true;
        Close();
    }
}

public class ActionItem
{
    public string ActionType { get; set; } = string.Empty;
    public string TargetDeviceId { get; set; } = string.Empty;
    public string TargetDeviceName { get; set; } = string.Empty;
    public object? Parameter { get; set; }
    public string ParameterDisplay { get; set; } = string.Empty;
}
