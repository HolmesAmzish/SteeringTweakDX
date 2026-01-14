using SharpDX.DirectInput;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System;

namespace SteeringTweakDX
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DirectInput _directInput;
        private Joystick _joystick;
        private List<DeviceInstance> _devices = new();
        private int _lastXValue = int.MinValue;
        private CancellationTokenSource _pollingCts;

        public MainWindow()
        {
            InitializeComponent();
            InitializeDirectInput();
        }

        private void InitializeDirectInput()
        {
            _directInput = new DirectInput();

            _devices = _directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly).ToList();

            // Wrap each DeviceInstance with a safe display name fallback because ProductName can be null/empty for some devices.
            var items = _devices.Select(d => new
            {
                Device = d,
                ProductName = !string.IsNullOrWhiteSpace(d.ProductName)
                    ? d.ProductName
                    : (!string.IsNullOrWhiteSpace(d.InstanceName) ? d.InstanceName : d.InstanceGuid.ToString())
            }).ToList();

            DeviceComboBox.ItemsSource = items;
            DeviceComboBox.DisplayMemberPath = "ProductName";
            DeviceComboBox.SelectedValuePath = "Device";

            if (_devices.Count == 0)
            {
                StatusText.Text = "Device not found";
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            var defaultDevice = _devices.FirstOrDefault(d => d.Type == DeviceType.Driving) ?? _devices.First();
            // Because we set SelectedValuePath = "Device", set SelectedValue to the DeviceInstance.
            DeviceComboBox.SelectedValue = defaultDevice;
        }

        private void DeviceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // SelectedValue will be the DeviceInstance because SelectedValuePath = "Device"
            if (DeviceComboBox.SelectedValue is DeviceInstance selected)
            {
                OpenDevice(selected);
            }
        }

        private void OpenDevice(DeviceInstance device)
        {
            StopPolling();

            try
            {
                _joystick?.Unacquire();
                _joystick?.Dispose();

                _joystick = new Joystick(_directInput, device.InstanceGuid);
                _joystick.Acquire();

                StatusText.Text = $"Connected: {device.ProductName}";
                StatusText.Foreground = Brushes.Green;

                StartJoystickPolling();
            }
            catch
            {
                StatusText.Text = $"Failed to open: {device.ProductName}";
                StatusText.Foreground = Brushes.Red;
            }
        }


        private void StartJoystickPolling()
        {
            _pollingCts = new CancellationTokenSource();
            var token = _pollingCts.Token;

            Task.Run(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        _joystick.Poll();
                        var state = _joystick.GetCurrentState();

                        int xValue = state.X - 32768;

                        if (xValue != _lastXValue)
                        {
                            _lastXValue = xValue;

                            Dispatcher.BeginInvoke(() =>
                            {
                                WheelBar.Value = xValue;
                                ValueText.Text = xValue.ToString();
                            });
                        }

                        Thread.Sleep(1);
                    }
                    catch
                    {
                        Dispatcher.BeginInvoke(() =>
                        {
                            StatusText.Text = "Device lost";
                            StatusText.Foreground = Brushes.Red;
                        });
                        break;
                    }
                }
            }, token);
        }
        private void StopPolling()
        {
            _pollingCts?.Cancel();
            _pollingCts = null;
        }

    }
}