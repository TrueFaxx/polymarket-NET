using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace PolyMarketPaperTraderAvalonia
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private readonly HttpClient _http = new HttpClient();

        public ObservableCollection<Market> Markets { get; } = new ObservableCollection<Market>();
        public ObservableCollection<TradeRecord> TradeHistory { get; } = new ObservableCollection<TradeRecord>();

        private bool _paperTrading = true;
        public bool PaperTrading
        {
            get => _paperTrading;
            set { _paperTrading = value; OnPropertyChanged(); OnPropertyChanged(nameof(BalanceText)); }
        }

        private double _virtualBalance = 1000000.0;
        public string BalanceText => $"Virtual Balance: ${_virtualBalance:F2} USDC (Paper: {PaperTrading})";

        public List<string> Sides { get; } = new List<string> { "BUY", "SELL" };

        private string _tokenId = string.Empty;
        public string TokenId { get => _tokenId; set { _tokenId = value; OnPropertyChanged(); } }

        private double _price = 0.5;
        public double Price { get => _price; set { _price = value; OnPropertyChanged(); } }

        private double _size = 100.0;
        public double Size { get => _size; set { _size = value; OnPropertyChanged(); } }

        public string Side { get; set; } = "BUY";

        private string _privateKey = string.Empty;
        public string PrivateKey { get => _privateKey; set { _privateKey = value; OnPropertyChanged(); } }

        private string _status = string.Empty;
        public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

        private Market? _selectedMarket;
        public Market? SelectedMarket
        {
            get => _selectedMarket;
            set
            {
                _selectedMarket = value;
                if (value != null)
                {
                    TokenId = value.YesTokenId ?? value.NoTokenId ?? string.Empty;
                    Price = value.YesPrice > 0 ? value.YesPrice : value.NoPrice;
                }
                OnPropertyChanged();
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            var refreshButton = this.FindControl<Button>("RefreshButton");
            if (refreshButton != null) refreshButton.Click += async (_, __) => await RefreshMarkets();

            var placeButton = this.FindControl<Button>("PlaceOrderButton");
            if (placeButton != null) placeButton.Click += async (_, __) => await PlaceOrder();

            _ = RefreshMarkets();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private async Task RefreshMarkets()
        {
            try
            {
                var json = await _http.GetStringAsync("https://gamma-api.polymarket.com/markets?active=true&limit=50");
                var markets = JsonConvert.DeserializeObject<List<Market>>(json) ?? new List<Market>();

                Markets.Clear();
                foreach (var m in markets)
                {
                    m.YesPrice = m.Tokens?.FirstOrDefault(t => t.Outcome == "Yes")?.Price ?? 0;
                    m.NoPrice = m.Tokens?.FirstOrDefault(t => t.Outcome == "No")?.Price ?? 0;
                    m.YesTokenId = m.Tokens?.FirstOrDefault(t => t.Outcome == "Yes")?.TokenId ?? string.Empty;
                    m.NoTokenId = m.Tokens?.FirstOrDefault(t => t.Outcome == "No")?.TokenId ?? string.Empty;
                    m.Volume ??= "N/A";
                    Markets.Add(m);
                }
                Status = "Markets loaded—go paper trade some Polymarket shit, you degen.";
            }
            catch (Exception ex)
            {
                Status = $"Market load fucked: {ex.Message}";
            }
        }

        private async Task PlaceOrder()
        {
            if (string.IsNullOrEmpty(TokenId) || Price <= 0 || Price >= 1 || Size <= 0)
            {
                Status = "Your inputs are dogshit—fix them.";
                return;
            }

            double cost = Side == "BUY" ? Price * Size : (1 - Price) * Size;

            if (PaperTrading)
            {
                if (Side == "BUY" && _virtualBalance < cost)
                {
                    Status = "Virtual wallet empty, you broke fuck.";
                    return;
                }

                _virtualBalance += Side == "SELL" ? cost : -cost;

                TradeHistory.Insert(0, new TradeRecord
                {
                    Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                    Type = "SIMULATED",
                    TokenId = TokenId,
                    Side = Side,
                    Price = Price,
                    Size = Size,
                    Cost = Side == "BUY" ? -cost : cost
                });

                Status = $"Paper {Side} executed: {Size} @ {Price:F3} (change: {(Side == "BUY" ? -cost : cost):F2})";
                OnPropertyChanged(nameof(BalanceText));
                return;
            }

            
            if (string.IsNullOrEmpty(PrivateKey))
            {
                Status = "No private key for real mode, stay paper.";
                return;
            }

            Status = "Real trading disabled—implement CLOB signing/HMAC if you wanna risk real money, idiot.";
        }

        public new event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class Market
    {
        public string Question { get; set; } = string.Empty;
        public string Volume { get; set; } = string.Empty;
        public double YesPrice { get; set; }
        public double NoPrice { get; set; }
        public string YesTokenId { get; set; } = string.Empty;
        public string NoTokenId { get; set; } = string.Empty;
        public List<TokenInfo> Tokens { get; set; } = new List<TokenInfo>();
    }

    public class TokenInfo
    {
        [JsonProperty("outcome")]
        public string Outcome { get; set; } = string.Empty;

        [JsonProperty("price")]
        public double Price { get; set; }

        [JsonProperty("token_id")]
        public string TokenId { get; set; } = string.Empty;
    }

    public class TradeRecord
    {
        public string Timestamp { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string TokenId { get; set; } = string.Empty;
        public string Side { get; set; } = string.Empty;
        public double Price { get; set; }
        public double Size { get; set; }
        public double Cost { get; set; }
    }
}