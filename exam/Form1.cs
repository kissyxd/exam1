using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TravelAgencyWF
{
    public partial class Form1 : Form
    {
        private readonly AppUser _currentUser;
        private AppDbContext _db = new();
        private List<Tour> _allTours = new();
        private System.Windows.Forms.Timer _liveTimer = new() { Interval = 3000 };

        private TabControl tabControl = new() { Dock = DockStyle.Fill };
        private DataGridView dgvTours = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true, AllowUserToAddRows = false, ReadOnly = true };
        private DataGridView dgvCountries = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true };
        private DataGridView dgvHotels = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true };
        private DataGridView dgvClients = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true };
        private DataGridView dgvBookings = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true, ReadOnly = true };

        private TextBox txtSearch = new() { Width = 180 };
        private ComboBox cmbStars = new() { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
        private NumericUpDown numTickets = new() { Minimum = 1, Maximum = 50, Value = 1, Width = 60 };
        private Label lblStatus = new() { Text = "Подключение...", Dock = DockStyle.Bottom, Height = 26, BackColor = Color.LightGray, Padding = new Padding(5) };

        private TextBox txtNewTourTitle = new() { Width = 140 };
        private ComboBox cmbNewTourCountry = new() { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        private TextBox txtNewHotelName = new() { Width = 130 };
        private NumericUpDown numNewHotelStars = new() { Minimum = 1, Maximum = 5, Value = 5, Width = 45 };
        private DateTimePicker dtpNewTourDate = new() { Width = 105, Format = DateTimePickerFormat.Short };
        private NumericUpDown numNewTourDays = new() { Minimum = 1, Maximum = 60, Value = 7, Width = 45 };
        private NumericUpDown numNewTourPrice = new() { Minimum = 1000, Maximum = 5000000, Increment = 5000, Value = 75000, Width = 80 };
        private NumericUpDown numNewTourSeats = new() { Minimum = 1, Maximum = 500, Value = 10, Width = 50 };

        public Form1(AppUser user)
        {
            InitializeComponent();
            _currentUser = user;
            Text = _currentUser.Role == "Admin"
                ? $"ИС Турагентство — АДМИНИСТРАТОР ({_currentUser.Login}) [Real-Time мониторинг]"
                : $"ИС Турагентство — ПОКУПАТЕЛЬ ({_currentUser.Client?.FullName ?? _currentUser.Login})";

            Size = new Size(1220, 680);
            StartPosition = FormStartPosition.CenterScreen;

            BuildInterface();

            Load += async (s, e) =>
            {
                await LoadDataAsync();
                if (_currentUser.Role == "Admin")
                {
                    _liveTimer.Tick += async (ts, te) => await RefreshLiveBookingsAsync();
                    _liveTimer.Start();
                }
            };
        }

        private void BuildInterface()
        {
            var topPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(5), BackColor = Color.WhiteSmoke };
            var btnRefresh = new Button { Text = "🔄 Обновить", AutoSize = true };
            btnRefresh.Click += async (s, e) => await LoadDataAsync();

            cmbStars.Items.AddRange(new object[] { "Все", "3", "4", "5" });
            cmbStars.SelectedIndex = 0;
            txtSearch.TextChanged += (s, e) => ApplyFilter();
            cmbStars.SelectedIndexChanged += (s, e) => ApplyFilter();

            topPanel.Controls.Add(btnRefresh);

            if (_currentUser.Role == "Admin")
            {
                var btnSave = new Button { Text = "💾 Сохранить справочники", AutoSize = true };
                btnSave.Click += async (s, e) => await SaveChangesAsync();
                topPanel.Controls.Add(btnSave);
            }

            topPanel.Controls.AddRange(new Control[] {
                new Label { Text = "  Поиск:", AutoSize = true, Margin = new Padding(10, 6, 0, 0) }, txtSearch,
                new Label { Text = "  Мин. звезд:", AutoSize = true, Margin = new Padding(10, 6, 0, 0) }, cmbStars
            });

            var tabTours = new TabPage("🌍 Доступные туры");
            tabTours.Controls.Add(dgvTours);

            if (_currentUser.Role == "Buyer")
            {
                var buyPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(8), BackColor = Color.AliceBlue };
                var btnBuy = new Button { Text = "🛒 Купить билеты на выбранный тур", BackColor = Color.MediumSeaGreen, ForeColor = Color.White, AutoSize = true };
                btnBuy.Click += async (s, e) => await BuyTicketsAsync();

                buyPanel.Controls.AddRange(new Control[] {
                    new Label { Text = "Количество билетов:", AutoSize = true, Margin = new Padding(0, 6, 0, 0) }, numTickets,
                    btnBuy
                });
                tabTours.Controls.Add(buyPanel);
            }
            else if (_currentUser.Role == "Admin")
            {
                var addTourPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 85, Padding = new Padding(8), BackColor = Color.Honeydew };
                var btnAddTour = new Button { Text = "➕ Добавить тур и отель", BackColor = Color.SeaGreen, ForeColor = Color.White, AutoSize = true, Margin = new Padding(10, 2, 0, 0) };
                btnAddTour.Click += async (s, e) => await AddNewTourAsync();

                addTourPanel.Controls.AddRange(new Control[] {
                    new Label { Text = "Тур:", AutoSize = true, Margin = new Padding(0, 6, 0, 0) }, txtNewTourTitle,
                    new Label { Text = "Страна:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, cmbNewTourCountry,
                    new Label { Text = "Отель:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, txtNewHotelName,
                    new Label { Text = "Звезд:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, numNewHotelStars,
                    new Label { Text = "Вылет:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, dtpNewTourDate,
                    new Label { Text = "Дней:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, numNewTourDays,
                    new Label { Text = "Цена:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, numNewTourPrice,
                    new Label { Text = "Мест:", AutoSize = true, Margin = new Padding(8, 6, 0, 0) }, numNewTourSeats,
                    btnAddTour
                });
                tabTours.Controls.Add(addTourPanel);
            }

            var tabBookings = new TabPage(_currentUser.Role == "Admin" ? "📡 Покупки в реальном времени" : "🎫 Мои билеты");
            tabBookings.Controls.Add(dgvBookings);

            tabControl.TabPages.Add(tabTours);
            tabControl.TabPages.Add(tabBookings);

            if (_currentUser.Role == "Admin")
            {
                var tabCountries = new TabPage("🏳 Страны");
                tabCountries.Controls.Add(dgvCountries);

                var tabHotels = new TabPage("🏨 Отели");
                tabHotels.Controls.Add(dgvHotels);

                var tabClients = new TabPage("👥 Клиенты");
                tabClients.Controls.Add(dgvClients);

                tabControl.TabPages.AddRange(new[] { tabCountries, tabHotels, tabClients });
            }

            Controls.Add(tabControl);
            Controls.Add(topPanel);
            Controls.Add(lblStatus);
        }

        private async Task LoadDataAsync()
        {
            try
            {
                _db.Dispose();
                _db = new AppDbContext();

                _allTours = await _db.Tours.Include(t => t.Hotel).ThenInclude(h => h!.Country).ToListAsync();
                ApplyFilter();
                await RefreshLiveBookingsAsync();

                if (_currentUser.Role == "Admin")
                {
                    await _db.Countries.LoadAsync();
                    await _db.Hotels.LoadAsync();
                    await _db.Clients.LoadAsync();

                    dgvCountries.DataSource = _db.Countries.Local.ToBindingList();
                    dgvHotels.DataSource = _db.Hotels.Local.ToBindingList();
                    dgvClients.DataSource = _db.Clients.Local.ToBindingList();
                    cmbNewTourCountry.DataSource = _db.Countries.Local.ToList();
                    cmbNewTourCountry.DisplayMember = "CountryName";
                    cmbNewTourCountry.ValueMember = "CountryId";
                }

                lblStatus.Text = $"Вход выполнен: {_currentUser.Login} ({_currentUser.Role})";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка БД: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task AddNewTourAsync()
        {
            string title = txtNewTourTitle.Text.Trim();
            string hotelName = txtNewHotelName.Text.Trim();

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(hotelName))
            {
                MessageBox.Show("Введите название тура и название отеля!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbNewTourCountry.SelectedValue is not int countryId)
            {
                MessageBox.Show("Выберите страну из списка!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                int stars = (int)numNewHotelStars.Value;
                var hotel = await _db.Hotels.FirstOrDefaultAsync(h =>
                h.HotelName.ToLower() == hotelName.ToLower() &&
                h.CountryId == countryId &&
                h.Stars == stars);
                if (hotel == null)
                {
                    hotel = new Hotel
                    {
                        HotelName = hotelName,
                        Stars = stars,
                        CountryId = countryId
                    };
                    _db.Hotels.Add(hotel);
                    await _db.SaveChangesAsync(); 
                }
                var newTour = new Tour
                {
                    TourTitle = title,
                    HotelId = hotel.HotelId,
                    StartDate = dtpNewTourDate.Value.Date,
                    DurationDays = (int)numNewTourDays.Value,
                    BasePrice = numNewTourPrice.Value,
                    AvailableSeats = (int)numNewTourSeats.Value
                };
                _db.Tours.Add(newTour);
                await _db.SaveChangesAsync();
                txtNewTourTitle.Clear();
                txtNewHotelName.Clear();
                MessageBox.Show("Новый тур и отель успешно добавлены в базу данных!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении тура:\n{ex.Message}", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private async Task RefreshLiveBookingsAsync()
        {
            try
            {
                using var liveDb = new AppDbContext();
                var query = liveDb.Bookings
                .Include(b => b.Tour)
                .Include(b => b.Client)
                .OrderByDescending(b => b.BookingDate)
                .AsQueryable();
                if (_currentUser.Role == "Buyer" && _currentUser.ClientId.HasValue)
                    query = query.Where(b => b.ClientId == _currentUser.ClientId.Value);
                var bookings = await query.ToListAsync();
                dgvBookings.DataSource = bookings.Select(b => new
                {
                    Номер_Брони = b.BookingId,
                    Дата_Покупки = b.BookingDate.ToString("dd.MM.yyyy"),
                    Покупатель = b.Client?.FullName ?? "Не указан",
                    Тур = b.Tour?.TourTitle,
                    Билетов = b.TicketsCount,
                    Итого_Оплачено = b.TotalAmount
                }).ToList();
                if (_currentUser.Role == "Admin")
                {
                    _allTours = await liveDb.Tours.Include(t => t.Hotel).ThenInclude(h => h!.Country).ToListAsync();
                    ApplyFilter();
                    lblStatus.Text = $"[Live-мониторинг] Всего продаж: {bookings.Count}";
                }
            }
            catch { }
        }
        private void ApplyFilter()
        {
            var query = _allTours.AsEnumerable();
            if (_currentUser.Role == "Buyer")
                query = query.Where(t => t.AvailableSeats > 0);
            string search = txtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(t => t.TourTitle.ToLower().Contains(search) || (t.Hotel?.Country?.CountryName.ToLower().Contains(search) ?? false));
            if (int.TryParse(cmbStars.SelectedItem?.ToString(), out int minStars))
                query = query.Where(t => t.Hotel?.Stars >= minStars);
            dgvTours.DataSource = query.Select(t => new
            {
                t.TourId,
                Название = t.TourTitle,
                Страна = t.Hotel?.Country?.CountryName,
                Отель = t.Hotel?.HotelName,
                Звезды = t.Hotel?.Stars,
                Вылет = t.StartDate.ToShortDateString(),
                Дней = t.DurationDays,
                Цена_Билета = t.BasePrice,
                Доступно_Мест = t.AvailableSeats
            }).ToList();
        }
        private async Task BuyTicketsAsync()
        {
            if (dgvTours.CurrentRow == null)
            {
                MessageBox.Show("Выберите тур из списка!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int tourId = (int)dgvTours.CurrentRow.Cells["TourId"].Value;
            int tickets = (int)numTickets.Value;
            int clientId = _currentUser.ClientId ?? 1;
            try
            {
                await _db.Database.ExecuteSqlRawAsync(
                "EXEC sp_CreateBooking @p0, @p1, NULL, @p2, 0",
                tourId, clientId, tickets);
                MessageBox.Show($"Вы успешно купили {tickets} бил.!", "Покупка завершена", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось купить билеты:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private async Task SaveChangesAsync()
        {
            try
            {
                await _db.SaveChangesAsync();
                MessageBox.Show("Справочники сохранены в БД!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}