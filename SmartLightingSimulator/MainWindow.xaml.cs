using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using SmartLightingSimulator.Dialogs;
using SmartLightingSimulator.Helpers;
using SmartLightingSimulator.Models;
using SmartLightingSimulator.RuleEngine;
using SmartLightingSimulator.Services;
using RuleEngineNS = SmartLightingSimulator.RuleEngine;

namespace SmartLightingSimulator;

public partial class MainWindow : Window
{
    private readonly List<Bulb> _bulbs = [];
    private readonly List<SensorBase> _sensors = [];
    private readonly ObservableCollection<LogEntry> _logs = [];
    private readonly SimulationEnvironment _environment = new();
    private RuleEngineNS.RuleEngine _ruleEngine;
    private SceneManager _sceneManager;
    private ScheduleManager _scheduleManager;
    private EnergyManager _energyManager;

    private DeviceBase? _selectedDevice;
    private DeviceBase? _draggingDevice;
    private Point _dragOffset;
    private bool _isDragging;

    private System.Timers.Timer? _updateTimer;

    public MainWindow()
    {
        InitializeComponent();

        _ruleEngine = new RuleEngineNS.RuleEngine(_bulbs, _sensors, _environment, AddLog);
        _sceneManager = new SceneManager(_bulbs, AddLog);
        _scheduleManager = new ScheduleManager(_ruleEngine, _environment, AddLog);
        _energyManager = new EnergyManager(_bulbs);

        if (LogsListBox != null)
        {
            LogsListBox.ItemsSource = _logs;
        }

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        InitializeDemoData();
        RefreshDeviceLists();
        RefreshScenesPanel();
        RefreshRulesList();
        RefreshSchedulesList();

        _environment.StartSimulation();
        _environment.EnvironmentChanged += Environment_EnvironmentChanged;
        _environment.TimeChanged += Environment_TimeChanged;

        _updateTimer = new System.Timers.Timer(500);
        _updateTimer.Elapsed += (s, e) => Dispatcher.Invoke(UpdateUI);
        _updateTimer.Start();

        AddLog(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "系统",
            Message = "智能照明控制系统模拟器已启动"
        });
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _environment.StopSimulation();
        _updateTimer?.Stop();
        _updateTimer?.Dispose();
    }

    private void InitializeDemoData()
    {
        var bulb1 = new Bulb { Name = "客厅主灯", X = 200, Y = 150, PowerConsumption = 15 };
        var bulb2 = new Bulb { Name = "餐厅灯", X = 400, Y = 250, PowerConsumption = 10 };
        var bulb3 = new Bulb { Name = "走廊灯", X = 600, Y = 150, PowerConsumption = 8 };
        _bulbs.AddRange(new[] { bulb1, bulb2, bulb3 });

        var lightSensor = new LightSensor { Name = "光线传感器1", X = 150, Y = 200 };
        var motionSensor = new MotionSensor { Name = "人体传感器1", X = 500, Y = 200 };
        _sensors.AddRange(new SensorBase[] { lightSensor, motionSensor });

        foreach (var bulb in _bulbs)
        {
            AddDeviceToCanvas(bulb);
        }
        foreach (var sensor in _sensors)
        {
            AddDeviceToCanvas(sensor);
        }

        var autoRule = new Rule
        {
            Name = "暗光有人自动开灯",
            ConditionExpression = "光线 < 300 && 有人",
            IsEnabled = true,
            Actions = new List<RuleAction>
            {
                new() { TargetDeviceId = bulb1.Id, ActionType = "TurnOn" },
                new() { TargetDeviceId = bulb2.Id, ActionType = "TurnOn" }
            }
        };
        _ruleEngine.AddRule(autoRule);

        var scheduleTask = new ScheduledTask
        {
            Name = "每天18:00开走廊灯",
            TriggerTime = new TimeSpan(18, 0, 0),
            Actions = new List<RuleAction>
            {
                new() { TargetDeviceId = bulb3.Id, ActionType = "TurnOn" }
            }
        };
        _scheduleManager.AddTask(scheduleTask);

        _sceneManager.RefreshSceneStates();
    }

    private void AddLog(LogEntry log)
    {
        Dispatcher.Invoke(() =>
        {
            _logs.Insert(0, log);
            if (_logs.Count > 200)
            {
                _logs.RemoveAt(_logs.Count - 1);
            }
        });
    }

    private void UpdateUI()
    {
        if (CurrentTimeText != null)
            CurrentTimeText.Text = _environment.SimulationTime.ToString("yyyy-MM-dd HH:mm:ss");
        if (LightIntensityText != null)
            LightIntensityText.Text = $"{_environment.LightIntensity:0} lux";
        if (PersonStatusText != null)
            PersonStatusText.Text = _environment.IsPersonPresent ? "有人" : "无人";

        foreach (var sensor in _sensors)
        {
            sensor.UpdateFromEnvironment(_environment);
        }

        _ruleEngine?.EvaluateRules();

        var stats = _energyManager?.CalculateStats();
        if (stats != null)
        {
            if (TotalPowerText != null)
                TotalPowerText.Text = $"{stats.TotalPowerW:0.##} W";
            if (TotalEnergyText != null)
                TotalEnergyText.Text = $"{stats.TotalEnergyKWh:0.####} kWh";
            if (EstimatedCostText != null)
                EstimatedCostText.Text = $"¥{stats.EstimatedCost:0.00}";
            if (RuntimeText != null)
                RuntimeText.Text = $"{stats.TotalRuntime.Hours:D2}:{stats.TotalRuntime.Minutes:D2}:{stats.TotalRuntime.Seconds:D2}";
        }
    }

    private void Environment_EnvironmentChanged(object? sender, EventArgs e)
    {
        AddLog(new LogEntry
        {
            Level = LogLevel.SensorChanged,
            Category = "环境",
            Message = $"环境变化 - 光照: {_environment.LightIntensity:0} lux, 人员: {(_environment.IsPersonPresent ? "存在" : "不存在")}"
        });
    }

    private void Environment_TimeChanged(object? sender, DateTime e)
    {
    }

    private void AddDeviceToCanvas(DeviceBase device)
    {
        if (RoomCanvas == null) return;
        var container = new Border
        {
            Width = 60,
            Height = 60,
            CornerRadius = new CornerRadius(30),
            Background = Brushes.Transparent,
            Tag = device
        };

        var grid = new Grid();

        if (device is Bulb bulb)
        {
            var outerCircle = new Ellipse
            {
                Width = 50,
                Height = 50,
                Fill = Brushes.Transparent,
                Stroke = Brushes.Transparent,
                StrokeThickness = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var innerCircle = new Ellipse
            {
                Width = 40,
                Height = 40,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            innerCircle.SetBinding(Shape.FillProperty,
                new System.Windows.Data.Binding("IsOn")
                {
                    Source = bulb,
                    Converter = (System.Windows.Data.IValueConverter)FindResource("BulbStateConverter")
                });

            var icon = new TextBlock
            {
                Text = "💡",
                FontSize = 20,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            grid.Children.Add(outerCircle);
            grid.Children.Add(innerCircle);
            grid.Children.Add(icon);
        }
        else if (device is LightSensor)
        {
            var outerCircle = new Ellipse
            {
                Width = 40,
                Height = 40,
                Fill = Brushes.Transparent,
                Stroke = Brushes.Transparent,
                StrokeThickness = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var innerCircle = new Ellipse
            {
                Width = 32,
                Height = 32,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            innerCircle.SetBinding(Shape.FillProperty,
                new System.Windows.Data.Binding("Value")
                {
                    Source = device,
                    Converter = (System.Windows.Data.IValueConverter)FindResource("SensorStateConverter")
                });

            var icon = new TextBlock
            {
                Text = "☀️",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            grid.Children.Add(outerCircle);
            grid.Children.Add(innerCircle);
            grid.Children.Add(icon);
        }
        else if (device is MotionSensor)
        {
            var outerCircle = new Ellipse
            {
                Width = 40,
                Height = 40,
                Fill = Brushes.Transparent,
                Stroke = Brushes.Transparent,
                StrokeThickness = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var innerCircle = new Ellipse
            {
                Width = 32,
                Height = 32,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            innerCircle.SetBinding(Shape.FillProperty,
                new System.Windows.Data.Binding("Value")
                {
                    Source = device,
                    Converter = (System.Windows.Data.IValueConverter)FindResource("SensorStateConverter")
                });

            var icon = new TextBlock
            {
                Text = "👤",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            grid.Children.Add(outerCircle);
            grid.Children.Add(innerCircle);
            grid.Children.Add(icon);
        }

        var nameLabel = new TextBlock
        {
            Text = device.Name,
            FontSize = 10,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 45, 0, 0)
        };

        var mainPanel = new StackPanel();
        mainPanel.Children.Add(grid);
        mainPanel.Children.Add(nameLabel);

        container.Child = mainPanel;

        container.MouseLeftButtonDown += DeviceElement_MouseLeftButtonDown;

        Canvas.SetLeft(container, device.X);
        Canvas.SetTop(container, device.Y);
        RoomCanvas.Children.Add(container);
    }

    private void DeviceElement_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is DeviceBase device)
        {
            SelectDevice(device);
            _draggingDevice = device;
            _dragOffset = e.GetPosition(border);
            _isDragging = true;
            border.CaptureMouse();
            e.Handled = true;
        }
    }

    private void RoomCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (RoomCanvas != null && e.Source == RoomCanvas)
        {
            SelectDevice(null);
        }
    }

    private void RoomCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging && _draggingDevice != null && RoomCanvas != null)
        {
            var pos = e.GetPosition(RoomCanvas);
            var newX = Math.Clamp(pos.X - _dragOffset.X, 0, RoomCanvas.ActualWidth - 60);
            var newY = Math.Clamp(pos.Y - _dragOffset.Y, 0, RoomCanvas.ActualHeight - 60);

            _draggingDevice.X = newX;
            _draggingDevice.Y = newY;

            foreach (var child in RoomCanvas.Children)
            {
                if (child is Border border && border.Tag == _draggingDevice)
                {
                    Canvas.SetLeft(border, newX);
                    Canvas.SetTop(border, newY);
                    break;
                }
            }
        }
    }

    private void RoomCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging && RoomCanvas != null)
        {
            _isDragging = false;
            _draggingDevice = null;
            foreach (var child in RoomCanvas.Children)
            {
                if (child is Border border)
                {
                    border.ReleaseMouseCapture();
                }
            }
        }
    }

    private void RoomCanvas_DragEnter(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.Copy;
    }

    private void RoomCanvas_Drop(object sender, DragEventArgs e)
    {
    }

    private void SelectDevice(DeviceBase? device)
    {
        _selectedDevice = device;
        HighlightSelectedDevice();
        UpdatePropertyPanel();
    }

    private void HighlightSelectedDevice()
    {
        if (RoomCanvas == null) return;
        foreach (var child in RoomCanvas.Children)
        {
            if (child is Border border && border.Child is StackPanel panel && panel.Children[0] is Grid grid)
            {
                var ellipse = grid.Children.OfType<Ellipse>().FirstOrDefault(e => e.StrokeThickness == 2);
                if (ellipse != null)
                {
                    ellipse.Stroke = border.Tag == _selectedDevice ? ColorHelper.Blue : Brushes.Transparent;
                }
            }
        }
    }

    private void UpdatePropertyPanel()
    {
        if (PropertyPanel == null) return;
        PropertyPanel.Content = null;

        if (_selectedDevice is Bulb bulb)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };

            var namePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            namePanel.Children.Add(new TextBlock { Text = "名称:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            var nameBox = new TextBox { Text = bulb.Name, Padding = new Thickness(6), Width = 180 };
            nameBox.TextChanged += (s, e) =>
            {
                bulb.Name = nameBox.Text;
                RefreshDeviceLists();
                if (RoomCanvas != null)
                {
                    foreach (var child in RoomCanvas.Children)
                    {
                        if (child is Border border && border.Tag == bulb && border.Child is StackPanel sp && sp.Children.Count > 1)
                        {
                            ((TextBlock)sp.Children[1]).Text = bulb.Name;
                        }
                    }
                }
            };
            namePanel.Children.Add(nameBox);
            panel.Children.Add(namePanel);

            var powerPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            powerPanel.Children.Add(new TextBlock { Text = "功率:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            var powerBox = new TextBox { Text = bulb.PowerConsumption.ToString(), Padding = new Thickness(6), Width = 100 };
            powerBox.LostFocus += (s, e) =>
            {
                if (double.TryParse(powerBox.Text, out var power))
                {
                    bulb.PowerConsumption = power;
                }
            };
            powerPanel.Children.Add(powerBox);
            powerPanel.Children.Add(new TextBlock { Text = "W", Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            panel.Children.Add(powerPanel);

            var switchPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            switchPanel.Children.Add(new TextBlock { Text = "开关:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            var switchBtn = new Button
            {
                Content = bulb.IsOn ? "关闭" : "打开",
                Padding = new Thickness(12, 6, 12, 6),
                Background = bulb.IsOn ? ColorHelper.Danger : ColorHelper.Success,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0)
            };
            switchBtn.Click += (s, e) =>
            {
                bulb.IsOn = !bulb.IsOn;
                switchBtn.Content = bulb.IsOn ? "关闭" : "打开";
                switchBtn.Background = bulb.IsOn ? ColorHelper.Danger : ColorHelper.Success;
                AddLog(new LogEntry
                {
                    Level = LogLevel.ActionExecuted,
                    Category = "手动控制",
                    Message = $"{bulb.Name} 已{(bulb.IsOn ? "打开" : "关闭")}"
                });
            };
            switchPanel.Children.Add(switchBtn);
            panel.Children.Add(switchPanel);

            var brightnessPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            var brightnessLabel = new StackPanel { Orientation = Orientation.Horizontal };
            brightnessLabel.Children.Add(new TextBlock { Text = "亮度:", Width = 60 });
            brightnessLabel.Children.Add(new TextBlock { Text = $"{bulb.Brightness}%", FontWeight = FontWeights.Bold });
            var brightnessSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = bulb.Brightness,
                Margin = new Thickness(0, 4, 0, 0),
                IsSnapToTickEnabled = true,
                TickFrequency = 1
            };
            brightnessSlider.ValueChanged += (s, e) =>
            {
                bulb.Brightness = (int)e.NewValue;
                ((TextBlock)brightnessLabel.Children[1]).Text = $"{bulb.Brightness}%";
            };
            brightnessPanel.Children.Add(brightnessLabel);
            brightnessPanel.Children.Add(brightnessSlider);
            panel.Children.Add(brightnessPanel);

            var tempPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            var tempLabel = new StackPanel { Orientation = Orientation.Horizontal };
            tempLabel.Children.Add(new TextBlock { Text = "色温:", Width = 60 });
            tempLabel.Children.Add(new TextBlock { Text = $"{bulb.ColorTemperature}K", FontWeight = FontWeights.Bold });
            var tempSlider = new Slider
            {
                Minimum = 2700,
                Maximum = 6500,
                Value = bulb.ColorTemperature,
                Margin = new Thickness(0, 4, 0, 0),
                IsSnapToTickEnabled = true,
                TickFrequency = 100
            };
            tempSlider.ValueChanged += (s, e) =>
            {
                bulb.ColorTemperature = (int)e.NewValue;
                ((TextBlock)tempLabel.Children[1]).Text = $"{bulb.ColorTemperature}K";
            };
            tempPanel.Children.Add(tempLabel);
            tempPanel.Children.Add(tempSlider);
            panel.Children.Add(tempPanel);

            PropertyPanel.Content = panel;
        }
        else if (_selectedDevice is SensorBase sensor)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };

            var namePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            namePanel.Children.Add(new TextBlock { Text = "名称:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            var nameBox = new TextBox { Text = sensor.Name, Padding = new Thickness(6), Width = 180 };
            nameBox.TextChanged += (s, e) =>
            {
                sensor.Name = nameBox.Text;
                RefreshDeviceLists();
            };
            namePanel.Children.Add(nameBox);
            panel.Children.Add(namePanel);

            var valuePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            valuePanel.Children.Add(new TextBlock { Text = "当前值:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            var valueText = new TextBlock { Text = $"{sensor.Value:0.#} {sensor.Unit}", FontWeight = FontWeights.Bold };
            valuePanel.Children.Add(valueText);
            panel.Children.Add(valuePanel);

            var timePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            timePanel.Children.Add(new TextBlock { Text = "更新时间:", Width = 60, VerticalAlignment = VerticalAlignment.Center });
            timePanel.Children.Add(new TextBlock { Text = sensor.LastUpdateTime.ToString("HH:mm:ss") });
            panel.Children.Add(timePanel);

            PropertyPanel.Content = panel;
        }
    }

    private void Device_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is DeviceBase device)
        {
            SelectDevice(device);
        }
    }

    private void RefreshDeviceLists()
    {
        if (BulbsListBox != null)
        {
            BulbsListBox.ItemsSource = null;
            BulbsListBox.ItemsSource = _bulbs;
        }
        if (SensorsListBox != null)
        {
            SensorsListBox.ItemsSource = null;
            SensorsListBox.ItemsSource = _sensors;
        }
    }

    private void RefreshScenesPanel()
    {
        if (ScenesPanel == null) return;
        ScenesPanel.Children.Clear();
        foreach (var scene in _sceneManager.Scenes)
        {
            var btn = new Button
            {
                Style = (Style)FindResource("SceneButton"),
                Content = $"{scene.Icon} {scene.Name}",
                Width = 120,
                Tag = scene.Id
            };
            btn.Click += (s, e) => _sceneManager.ApplyScene(scene.Id);
            btn.ToolTip = scene.Description;
            ScenesPanel.Children.Add(btn);
        }
    }

    private void RefreshRulesList()
    {
        if (RulesListBox != null)
        {
            RulesListBox.ItemsSource = null;
            RulesListBox.ItemsSource = _ruleEngine.Rules;
        }
    }

    private void RefreshSchedulesList()
    {
        if (SchedulesListBox != null)
        {
            SchedulesListBox.ItemsSource = null;
            SchedulesListBox.ItemsSource = _scheduleManager.Tasks;
        }
    }

    private void AddBulb_Click(object sender, RoutedEventArgs e)
    {
        var bulb = new Bulb
        {
            Name = $"灯泡{_bulbs.Count + 1}",
            X = 100 + _bulbs.Count * 60,
            Y = 100,
            PowerConsumption = 10
        };
        _bulbs.Add(bulb);
        AddDeviceToCanvas(bulb);
        RefreshDeviceLists();
        _sceneManager.RefreshSceneStates();
        RefreshScenesPanel();
        AddLog(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "设备管理",
            Message = $"已添加灯泡: {bulb.Name}"
        });
    }

    private void AddLightSensor_Click(object sender, RoutedEventArgs e)
    {
        var sensor = new LightSensor
        {
            Name = $"光线传感器{_sensors.OfType<LightSensor>().Count() + 1}",
            X = 100 + _sensors.Count * 40,
            Y = 200
        };
        _sensors.Add(sensor);
        AddDeviceToCanvas(sensor);
        RefreshDeviceLists();
        AddLog(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "设备管理",
            Message = $"已添加光线传感器: {sensor.Name}"
        });
    }

    private void AddMotionSensor_Click(object sender, RoutedEventArgs e)
    {
        var sensor = new MotionSensor
        {
            Name = $"人体传感器{_sensors.OfType<MotionSensor>().Count() + 1}",
            X = 100 + _sensors.Count * 40,
            Y = 300
        };
        _sensors.Add(sensor);
        AddDeviceToCanvas(sensor);
        RefreshDeviceLists();
        AddLog(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "设备管理",
            Message = $"已添加人体传感器: {sensor.Name}"
        });
    }

    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDevice == null)
        {
            MessageBox.Show("请先选择要删除的设备", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show($"确定要删除 {_selectedDevice.Name} 吗?", "确认删除",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            RemoveDevice(_selectedDevice);
            SelectDevice(null);
        }
    }

    private void RemoveDevice(DeviceBase device)
    {
        if (RoomCanvas != null)
        {
            for (int i = RoomCanvas.Children.Count - 1; i >= 0; i--)
            {
                if (RoomCanvas.Children[i] is Border border && border.Tag == device)
                {
                    RoomCanvas.Children.RemoveAt(i);
                    break;
                }
            }
        }

        if (device is Bulb bulb)
        {
            _bulbs.Remove(bulb);
        }
        else if (device is SensorBase sensor)
        {
            _sensors.Remove(sensor);
        }

        RefreshDeviceLists();
        _sceneManager.RefreshSceneStates();
        RefreshScenesPanel();

        AddLog(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "设备管理",
            Message = $"已删除设备: {device.Name}"
        });
    }

    private void LightIntensitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_environment != null)
        {
            _environment.LightIntensity = e.NewValue;
        }
    }

    private void TimeSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_environment != null)
        {
            _environment.TimeSpeedMultiplier = e.NewValue;
        }
        if (TimeSpeedText != null)
        {
            TimeSpeedText.Text = $"{e.NewValue:0}x";
        }
    }

    private void SetTime_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "设置时间",
            Width = 300,
            Height = 280,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
        };

        var panel = new StackPanel { Margin = new Thickness(16) };
        var timePicker = new System.Windows.Controls.DatePicker
        {
            SelectedDate = _environment.SimulationTime.Date,
            Margin = new Thickness(0, 0, 0, 8)
        };
        var hourSlider = new Slider { Minimum = 0, Maximum = 23, Value = _environment.SimulationTime.Hour, TickFrequency = 1, IsSnapToTickEnabled = true };
        var minuteSlider = new Slider { Minimum = 0, Maximum = 59, Value = _environment.SimulationTime.Minute, TickFrequency = 1, IsSnapToTickEnabled = true };
        var timeLabel = new TextBlock { Text = $"当前设置: {_environment.SimulationTime:yyyy-MM-dd HH:mm}", Margin = new Thickness(0, 8, 0, 16) };

        hourSlider.ValueChanged += (s, e) =>
        {
            var dt = timePicker.SelectedDate ?? DateTime.Today;
            timeLabel.Text = $"当前设置: {dt:yyyy-MM-dd} {hourSlider.Value:D2}:{minuteSlider.Value:D2}";
        };
        minuteSlider.ValueChanged += (s, e) =>
        {
            var dt = timePicker.SelectedDate ?? DateTime.Today;
            timeLabel.Text = $"当前设置: {dt:yyyy-MM-dd} {hourSlider.Value:D2}:{minuteSlider.Value:D2}";
        };

        var okBtn = new Button { Content = "确定", Background = ColorHelper.Blue, Foreground = Brushes.White, Padding = new Thickness(16, 8, 16, 8), BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Right };
        okBtn.Click += (s, e) =>
        {
            var dt = timePicker.SelectedDate ?? DateTime.Today;
            var newTime = dt.AddHours(hourSlider.Value).AddMinutes(minuteSlider.Value);
            _environment.SetTime(newTime);
            dialog.DialogResult = true;
            dialog.Close();
        };

        panel.Children.Add(new TextBlock { Text = "选择日期:", Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(timePicker);
        panel.Children.Add(new TextBlock { Text = "小时:", Margin = new Thickness(0, 8, 0, 4) });
        panel.Children.Add(hourSlider);
        panel.Children.Add(new TextBlock { Text = "分钟:", Margin = new Thickness(0, 8, 0, 4) });
        panel.Children.Add(minuteSlider);
        panel.Children.Add(timeLabel);
        panel.Children.Add(okBtn);

        dialog.Content = panel;
        dialog.ShowDialog();
    }

    private void TriggerMovement_Click(object sender, RoutedEventArgs e)
    {
        _environment.TriggerPersonMovement();
        if (PersonStatusText != null)
        {
            var storyboard = new Storyboard();
            var colorAnim = new ColorAnimation
            {
                From = Color.FromRgb(34, 197, 94),
                To = Color.FromRgb(148, 163, 184),
                Duration = TimeSpan.FromSeconds(5),
                FillBehavior = FillBehavior.Stop
            };
            PersonStatusText.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            storyboard.Children.Add(colorAnim);
            Storyboard.SetTarget(colorAnim, PersonStatusText);
            Storyboard.SetTargetProperty(colorAnim, new PropertyPath("(TextBlock.Foreground).(SolidColorBrush.Color)"));
            storyboard.Begin();
        }
    }

    private void AddRule_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RuleEditorDialog(null, _bulbs, _sensors) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Rule != null)
        {
            _ruleEngine.AddRule(dialog.Rule);
            RefreshRulesList();
        }
    }

    private void ManageRules_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "管理规则",
            Width = 600,
            Height = 500,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
        };

        var panel = new Grid { Margin = new Thickness(16) };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var listBox = new ListBox { BorderBrush = ColorHelper.GrayLight, BorderThickness = new Thickness(1) };
        listBox.ItemTemplate = new DataTemplate(() =>
        {
            var container = new Border { Background = ColorHelper.FromHex("#F8FAFC"), Padding = new Thickness(8), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(4) };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };

            var checkBox = new CheckBox { IsEnabled = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            checkBox.SetBinding(CheckBox.IsCheckedProperty, new System.Windows.Data.Binding("IsEnabled") { Mode = System.Windows.Data.BindingMode.TwoWay });
            checkBox.Checked += (s, e) => { if (listBox.SelectedItem is Rule r) { _ruleEngine.UpdateRule(r); } };
            checkBox.Unchecked += (s, e) => { if (listBox.SelectedItem is Rule r) { _ruleEngine.UpdateRule(r); } };

            var nameText = new TextBlock { Text = "", Width = 120, TextTrimming = TextTrimming.CharacterEllipsis };
            nameText.SetBinding(TextBlock.TextProperty, "Name");

            var condText = new TextBlock { Text = "", Width = 200, Foreground = ColorHelper.Gray, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
            condText.SetBinding(TextBlock.TextProperty, "ConditionExpression");

            var countText = new TextBlock { Text = "", Margin = new Thickness(8, 0, 0, 0), Foreground = ColorHelper.Gray };
            countText.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("TriggerCount") { StringFormat = "触发 {0} 次" });

            sp.Children.Add(checkBox);
            sp.Children.Add(nameText);
            sp.Children.Add(condText);
            sp.Children.Add(countText);
            container.Child = sp;
            return container;
        });
        listBox.ItemsSource = _ruleEngine.Rules.ToList();

        var buttonsPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var editBtn = new Button { Content = "编辑", Background = ColorHelper.Blue, Foreground = Brushes.White, Padding = new Thickness(12, 6, 12, 6), BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 8, 0) };
        var deleteBtn = new Button { Content = "删除", Background = ColorHelper.Danger, Foreground = Brushes.White, Padding = new Thickness(12, 6, 12, 6), BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 8, 0) };
        var closeBtn = new Button { Content = "关闭", Background = ColorHelper.Gray, Foreground = Brushes.White, Padding = new Thickness(12, 6, 12, 6), BorderThickness = new Thickness(0) };

        editBtn.Click += (s, e) =>
        {
            if (listBox.SelectedItem is Rule selected)
            {
                var editDialog = new RuleEditorDialog(selected, _bulbs, _sensors) { Owner = this };
                if (editDialog.ShowDialog() == true && editDialog.Rule != null)
                {
                    _ruleEngine.UpdateRule(editDialog.Rule);
                    listBox.ItemsSource = _ruleEngine.Rules.ToList();
                    RefreshRulesList();
                }
            }
        };

        deleteBtn.Click += (s, e) =>
        {
            if (listBox.SelectedItem is Rule selected)
            {
                var result = MessageBox.Show($"确定要删除规则 '{selected.Name}' 吗?", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    _ruleEngine.RemoveRule(selected.Id);
                    listBox.ItemsSource = _ruleEngine.Rules.ToList();
                    RefreshRulesList();
                }
            }
        };

        closeBtn.Click += (s, e) => dialog.Close();

        buttonsPanel.Children.Add(editBtn);
        buttonsPanel.Children.Add(deleteBtn);
        buttonsPanel.Children.Add(closeBtn);

        panel.Children.Add(new TextBlock { Text = "规则列表", Style = (Style)FindResource("SectionTitle") });
        Grid.SetRow(listBox, 1);
        panel.Children.Add(listBox);
        Grid.SetRow(buttonsPanel, 2);
        panel.Children.Add(buttonsPanel);

        dialog.Content = panel;
        dialog.ShowDialog();
    }

    private void AddSchedule_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "添加定时任务",
            Width = 400,
            Height = 380,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
        };

        var panel = new StackPanel { Margin = new Thickness(16) };

        var namePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        namePanel.Children.Add(new TextBlock { Text = "名称:", Width = 80, VerticalAlignment = VerticalAlignment.Center });
        var nameBox = new TextBox { Text = "定时任务", Padding = new Thickness(6), Width = 250, BorderBrush = ColorHelper.GrayLight, BorderThickness = new Thickness(1) };
        namePanel.Children.Add(nameBox);

        var timePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        timePanel.Children.Add(new TextBlock { Text = "时间:", Width = 80, VerticalAlignment = VerticalAlignment.Center });
        var hourSlider = new Slider { Minimum = 0, Maximum = 23, Value = 18, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 120 };
        var minuteSlider = new Slider { Minimum = 0, Maximum = 59, Value = 0, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 120 };
        var timeLabel = new TextBlock { Text = "18:00", Width = 60, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold };
        hourSlider.ValueChanged += (s, e) => timeLabel.Text = $"{(int)hourSlider.Value:D2}:{(int)minuteSlider.Value:D2}";
        minuteSlider.ValueChanged += (s, e) => timeLabel.Text = $"{(int)hourSlider.Value:D2}:{(int)minuteSlider.Value:D2}";
        timePanel.Children.Add(hourSlider);
        timePanel.Children.Add(minuteSlider);
        timePanel.Children.Add(timeLabel);

        var bulbPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        bulbPanel.Children.Add(new TextBlock { Text = "目标灯泡:", Width = 80, VerticalAlignment = VerticalAlignment.Center });
        var bulbCombo = new ComboBox { Width = 200, DisplayMemberPath = "Name", SelectedValuePath = "Id", ItemsSource = _bulbs, BorderBrush = ColorHelper.GrayLight, BorderThickness = new Thickness(1) };
        if (_bulbs.Count > 0) bulbCombo.SelectedIndex = 0;
        bulbPanel.Children.Add(bulbCombo);

        var actionPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        actionPanel.Children.Add(new TextBlock { Text = "动作:", Width = 80, VerticalAlignment = VerticalAlignment.Center });
        var actionCombo = new ComboBox { Width = 200, BorderBrush = ColorHelper.GrayLight, BorderThickness = new Thickness(1) };
        actionCombo.Items.Add(new ComboBoxItem { Content = "打开", Tag = "TurnOn" });
        actionCombo.Items.Add(new ComboBoxItem { Content = "关闭", Tag = "TurnOff" });
        actionCombo.SelectedIndex = 0;
        actionPanel.Children.Add(actionCombo);

        var okBtn = new Button { Content = "确定", Background = ColorHelper.Blue, Foreground = Brushes.White, Padding = new Thickness(16, 8, 16, 8), BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Right };
        okBtn.Click += (s, e) =>
        {
            if (bulbCombo.SelectedItem is Bulb bulb && actionCombo.SelectedItem is ComboBoxItem item)
            {
                var task = new ScheduledTask
                {
                    Name = nameBox.Text.Trim(),
                    TriggerTime = new TimeSpan((int)hourSlider.Value, (int)minuteSlider.Value, 0),
                    Actions = new List<RuleAction>
                    {
                        new() { TargetDeviceId = bulb.Id, ActionType = item.Tag?.ToString() ?? "TurnOn" }
                    }
                };
                _scheduleManager.AddTask(task);
                RefreshSchedulesList();
                dialog.DialogResult = true;
                dialog.Close();
            }
        };

        panel.Children.Add(namePanel);
        panel.Children.Add(new TextBlock { Text = "触发时间", FontWeight = FontWeights.SemiBold, Foreground = ColorHelper.GrayDark, Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(timePanel);
        panel.Children.Add(bulbPanel);
        panel.Children.Add(actionPanel);
        panel.Children.Add(okBtn);

        dialog.Content = panel;
        dialog.ShowDialog();
    }

    private void ExportRules_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON 文件 (*.json)|*.json",
            FileName = "rules.json",
            Title = "导出规则"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = ConfigManager.ExportRules(_ruleEngine.Rules);
                ConfigManager.ExportToFile(dialog.FileName, json);
                AddLog(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "配置管理",
                    Message = $"规则已导出到: {dialog.FileName}"
                });
                MessageBox.Show("导出成功!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ImportRules_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "JSON 文件 (*.json)|*.json",
            Title = "导入规则"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = ConfigManager.ImportFromFile(dialog.FileName);
                var rules = ConfigManager.ImportRules(json);
                foreach (var rule in rules)
                {
                    _ruleEngine.AddRule(rule);
                }
                RefreshRulesList();
                AddLog(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "配置管理",
                    Message = $"已从 {dialog.FileName} 导入 {rules.Count} 条规则"
                });
                MessageBox.Show($"成功导入 {rules.Count} 条规则!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ExportAll_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON 文件 (*.json)|*.json",
            FileName = "lighting_config.json",
            Title = "导出全部配置"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = ConfigManager.ExportAll(_bulbs, _sensors, _ruleEngine.Rules, _sceneManager.Scenes, _scheduleManager.Tasks);
                ConfigManager.ExportToFile(dialog.FileName, json);
                AddLog(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "配置管理",
                    Message = $"全部配置已导出到: {dialog.FileName}"
                });
                MessageBox.Show("导出成功!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ImportAll_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "JSON 文件 (*.json)|*.json",
            Title = "导入全部配置"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = ConfigManager.ImportFromFile(dialog.FileName);
                var config = ConfigManager.ImportAll(json);

                RoomCanvas?.Children.Clear();
                _bulbs.Clear();
                _sensors.Clear();

                foreach (var bulb in config.Bulbs)
                {
                    _bulbs.Add(bulb);
                    AddDeviceToCanvas(bulb);
                }

                foreach (var sensor in config.Sensors)
                {
                    _sensors.Add(sensor);
                    AddDeviceToCanvas(sensor);
                }

                foreach (var rule in config.Rules)
                {
                    _ruleEngine.AddRule(rule);
                }

                foreach (var task in config.ScheduledTasks)
                {
                    _scheduleManager.AddTask(task);
                }

                _sceneManager.RefreshSceneStates();
                RefreshDeviceLists();
                RefreshScenesPanel();
                RefreshRulesList();
                RefreshSchedulesList();

                AddLog(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "配置管理",
                    Message = $"已从 {dialog.FileName} 导入全部配置"
                });
                MessageBox.Show("导入成功!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ClearLogs_Click(object sender, RoutedEventArgs e)
    {
        _logs.Clear();
    }
}
