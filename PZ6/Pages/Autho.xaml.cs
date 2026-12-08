using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PZ6.Models;
using PZ6.Services;

namespace PZ6.Pages
{
    public partial class Autho : Page
    {
        private static int lockoutCount = 0;
        private static int failedAttempts = 0;
        private DispatcherTimer lockoutTimer;
        private int secondsLeft = 0;

        public Autho()
        {
            InitializeComponent();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            if (lockoutTimer != null)
            {
                lockoutTimer.Stop();
            }
        }

        private void chkShowPassword_Checked(object sender, RoutedEventArgs e)
        {
        }

        private void chkShowPassword_Unchecked(object sender, RoutedEventArgs e)
        {
        }

        private void GenerateCaptcha()
        {
            tblCaptcha.Visibility = Visibility.Visible;
            spCaptcha.Visibility = Visibility.Visible;
            tbiCaptcha.Visibility = Visibility.Visible;

            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            tbiCaptcha.Text = captchaText;
        }

        private void btnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            tbiCaptcha.Text = captchaText;
            tbCaptcha.Clear();
        }

        private void StartLockout()
        {
            if (lockoutCount == 0) secondsLeft = 30;
            else if (lockoutCount == 1) secondsLeft = 60;
            else secondsLeft = 180;

            if (lockoutCount < 2) lockoutCount++;

            tblTimer.Visibility = Visibility.Visible;
            txtLogin.IsEnabled = false;
            txtPassword.IsEnabled = false;
            tbCaptcha.IsEnabled = false;
            btnEnter.IsEnabled = false;
            btnRefreshCaptcha.IsEnabled = false;

            if (lockoutTimer != null)
            {
                lockoutTimer.Stop();
                lockoutTimer.Tick -= LockoutTimer_Tick;
            }

            lockoutTimer = new DispatcherTimer();
            lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            lockoutTimer.Tick += LockoutTimer_Tick;
            lockoutTimer.Start();

            tblTimer.Text = $"Превышено число попыток. Повторный ввод доступен через: {secondsLeft} сек.";
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            secondsLeft--;

            if (secondsLeft > 0)
            {
                tblTimer.Text = $"Превышено число попыток. Повторный ввод доступен через: {secondsLeft} сек.";
            }
            else
            {
                lockoutTimer.Stop();
                lockoutTimer.Tick -= LockoutTimer_Tick;
                tblTimer.Visibility = Visibility.Hidden;

                txtLogin.IsEnabled = true;
                txtPassword.IsEnabled = true;
                tbCaptcha.IsEnabled = true;
                btnEnter.IsEnabled = true;
                btnRefreshCaptcha.IsEnabled = true;

                failedAttempts = 0;
                lockoutCount = 0;

                tblCaptcha.Visibility = Visibility.Hidden;
                spCaptcha.Visibility = Visibility.Hidden;
                tbiCaptcha.Visibility = Visibility.Hidden;
                txtPassword.Clear();
                tbCaptcha.Clear();
            }
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            if (lockoutTimer != null && lockoutTimer.IsEnabled) return;

            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }

            TimeSpan now = DateTime.Now.TimeOfDay;
            if (now < new TimeSpan(10, 0, 0) || now > new TimeSpan(19, 0, 0))
            {
                MessageBox.Show("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");

                LeasingCompanyEntities dbLog = Helper.GetContext();
                LoginHistory historyLog = new LoginHistory
                {
                    UserLogin = login,
                    AttemptTime = DateTime.Now,
                    IsSuccess = false,
                    FailReason = "Попытка входа в нерабочее время"
                };
                dbLog.LoginHistory.Add(historyLog);
                dbLog.SaveChanges();
                return;
            }

            if (failedAttempts >= 1)
            {
                if (string.IsNullOrWhiteSpace(tbCaptcha.Text) ||
                    !string.Equals(tbCaptcha.Text.Trim(), tbiCaptcha.Text, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Неверная капча!");

                    failedAttempts++;
                    if (failedAttempts >= 3)
                    {
                        int seconds = lockoutCount == 0 ? 30 : (lockoutCount == 1 ? 60 : 180);
                        MessageBox.Show($"Превышено число попыток! Форма заблокирована на {seconds} секунд.");
                        StartLockout();
                    }
                    else
                    {
                        tbiCaptcha.Text = CaptchaGenerator.GenerateCaptchaText(6);
                        tbCaptcha.Clear();
                    }
                    return;
                }
            }

            string hashedPassword = Hash.HashPassword(password);

            LeasingCompanyEntities db = Helper.GetContext();
            var client = db.Clients.FirstOrDefault(x => x.Login == login && x.PasswordHash == hashedPassword);

            LoginHistory history = new LoginHistory
            {
                UserLogin = login,
                AttemptTime = DateTime.Now,
                IsSuccess = (client != null),
                FailReason = (client == null) ? "Неверный логин или пароль" : null
            };
            db.LoginHistory.Add(history);
            db.SaveChanges();

            if (client != null)
            {
                MessageBox.Show($"Вы вошли как: {client.FirstName} {client.LastName}");

                failedAttempts = 0;
                lockoutCount = 0;

                NavigationService.Navigate(new Client(client, "Клиент"));
            }
            else
            {
                failedAttempts++;

                if (failedAttempts == 1)
                {
                    MessageBox.Show("Неверный логин или пароль! Введите капчу. Осталось попыток: 2");
                    GenerateCaptcha();
                }
                else if (failedAttempts == 2)
                {
                    MessageBox.Show("Неверный логин или пароль! Осталось попыток: 1");
                    tbiCaptcha.Text = CaptchaGenerator.GenerateCaptchaText(6);
                    tbCaptcha.Clear();
                }
                else if (failedAttempts >= 3)
                {
                    int seconds = lockoutCount == 0 ? 30 : (lockoutCount == 1 ? 60 : 180);
                    MessageBox.Show($"Превышено число попыток! Форма заблокирована на {seconds} секунд.");
                    StartLockout();
                }

                txtPassword.Clear();
                tbCaptcha.Clear();
            }
        }

        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            if (now < new TimeSpan(10, 0, 0) || now > new TimeSpan(19, 0, 0))
            {
                MessageBox.Show("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");
                return;
            }

            NavigationService.Navigate(new Client(null, "Гость"));
        }
    }
}