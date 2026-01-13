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


namespace SteeringTweakDX
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DirectInput _directInput;
        private Joystick _joystick;
        private int _lastXValue = int.MinValue;

        public MainWindow()
        {
            InitializeComponent();
            InitializeDirectInput();
        }

        private void InitializeDirectInput()
        {
            _directInput = new DirectInput();

            var deviceInstance = _directInput.GetDevices(DeviceType.Driving, DeviceEnumerationFlags.AllDevices).FirstOrDefault()
                                 ?? _directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly).FirstOrDefault();

            if (deviceInstance != null)
            {
                _joystick = new Joystick(_directInput, deviceInstance.InstanceGuid);
                _joystick.Acquire();

                StatusText.Text = $"Connected: {deviceInstance.ProductName}";
                StatusText.Foreground = System.Windows.Media.Brushes.Green;

                StartJoystickPolling();
            }
            else
            {
                StatusText.Text = "Device not found";
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        private void StartJoystickPolling()
        {
            Task.Run(() =>
            {
                while (true)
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
                        });
                        break;
                    }
                }
            });
        }
    }
}