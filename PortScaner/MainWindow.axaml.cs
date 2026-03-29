using Avalonia.Controls;
using Avalonia.Threading;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace PortScaner
{
    public partial class MainWindow : Window
    {
        public string host;
        public int min;
        public int max;
        public int thredsCount;
        public class tmp
        {
            public string name { get; set; }
        }
        public ObservableCollection<tmp> tmps { get; set; } = new ObservableCollection<tmp>();
        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void StartBtn_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            //tmps.Add(new tmp { name = "asd" });
            //ProgBar.Value += 5;
            tmps.Clear();
            Scan();
            statusTextBox.Text = "Сканирование...";
            PortsListbox.ItemsSource = tmps;
        }

        public async Task Scan()
        {
            string host = PortTextBox.Text;

            if (!int.TryParse(MinTextBox.Text, out int min)) min = 1;
            if (!int.TryParse(MaxTextBox.Text, out int max)) return;
            if (!int.TryParse(ThredsTextBox.Text, out int threadsCount)) return;

            Queue<int> ports = new Queue<int>();
            for (int i = min; i <= max; i++)
            ports.Enqueue(i);

            object locker = new object();
            int total = max - min + 1;
            double done = 0;

            List<Task> tasks = new();

            for (int i = 0; i < threadsCount; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    while (true)
                    {
                        int port;

                        lock (locker)
                        {
                            if (ports.Count == 0) return;
                            port = ports.Dequeue();
                        }

                        bool open = await ConnectionAsync(host, port);

                        if (open == true)
                        {
                            await Dispatcher.UIThread.InvokeAsync(() =>
                            {
                                tmps.Add(new tmp { name = port.ToString() });
                            });
                        }

                        lock (locker)
                        {
                            done++;
                            double progress = done / total * 100;

                            Dispatcher.UIThread.Post(() =>
                            {
                                ProgBar.Value = progress;
                                statusTextBox.Text = $"Найдено: {tmps.Count}";
                            });
                        }
                    }
                }));
            }

            await Task.WhenAll(tasks);

            statusTextBox.Text = $"Завершено: {tmps.Count} портов открыто";
        }

        static async Task<bool> ConnectionAsync(string ip, int port)
        {
            using TcpClient client = new TcpClient();

            var connectTask = client.ConnectAsync(ip, port);
            var timeoutTask = Task.Delay(200);

            var completed = await Task.WhenAny(connectTask, timeoutTask);

            return completed == connectTask && client.Connected;
        }
    }
}