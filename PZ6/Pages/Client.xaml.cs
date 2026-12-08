using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PZ6.Models;

namespace PZ6.Pages
{
    public partial class Client : Page
    {
        private DispatcherTimer _timer;
        private Clients _currentUser;

        public Client(Clients user, string role)
        {
            InitializeComponent();
            _currentUser = user;

            UpdateGreeting();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();

            Timer_Tick(null, null);
        }

        private void UpdateGreeting()
        {
            if (_currentUser == null)
            {
                lblGreeting.Text = "Вы вошли как гость";
                return;
            }

            string fio = string.Join(" ", new[] { _currentUser.LastName, _currentUser.FirstName, _currentUser.MiddleName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

            TimeSpan now = DateTime.Now.TimeOfDay;
            string greeting = "";

            if (now >= new TimeSpan(10, 0, 0) && now <= new TimeSpan(12, 0, 59))
                greeting = "Доброе утро";
            else if (now >= new TimeSpan(12, 1, 0) && now <= new TimeSpan(17, 0, 59))
                greeting = "Добрый день";
            else if (now >= new TimeSpan(17, 1, 0) && now <= new TimeSpan(19, 0, 0))
                greeting = "Добрый вечер";

            lblGreeting.Text = $"{greeting}, {fio}!";
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            TimeSpan endOfDay = new TimeSpan(19, 0, 0);

            if (now > endOfDay)
            {
                _timer.Stop();
                MessageBox.Show("Рабочий день окончен. Сеанс завершен.");
                NavigationService.Navigate(new Autho());
                return;
            }

            UpdateGreeting();

            TimeSpan remaining = endOfDay - now;

            if (remaining.TotalSeconds > 0)
            {
                lblTimer.Text = $"До конца смены: {remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
            }
            else
            {
                lblTimer.Text = "До конца смены: 00:00:00";
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            NavigationService.Navigate(new Autho());
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            _timer?.Stop();
        }
    }
}