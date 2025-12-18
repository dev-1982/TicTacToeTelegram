using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace TicTacToeTelegram
{
    public partial class MainWindow : Window
    {
        private char[] board = new char[9]; // 'X', 'O', or '\0'
        private bool playerTurn = true;     // Player is X
        private bool gameOver = false;

        // TODO: Замените на реальные значения
        private const string BotToken = "YOUR_TELEGRAM_BOT_TOKEN";
        private const string ChatId = "YOUR_CHAT_ID";

        public MainWindow()
        {
            InitializeComponent();
            NewGame();
        }

        private void NewGame()
        {
            Array.Fill(board, '\0');
            playerTurn = true;
            gameOver = false;

            foreach (var btn in GetButtons())
            {
                btn.Content = "";
                btn.IsEnabled = true;
                btn.BorderBrush = FindResource("Accent") as System.Windows.Media.Brush;
                btn.Background = FindResource("Soft") as System.Windows.Media.Brush;
            }

            StatusText.Text = "Ваш ход: X";
            ResultText.Visibility = Visibility.Collapsed;
            PromoBorder.Visibility = Visibility.Collapsed;
            RestartBtn.Visibility = Visibility.Collapsed;
            NewGameBtn.Visibility = Visibility.Visible;
        }

        private Button[] GetButtons() => new[]
        {
            B0,B1,B2,B3,B4,B5,B6,B7,B8
        };

        private void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (gameOver) return;
            var btn = (Button)sender;
            int index = Array.IndexOf(GetButtons(), btn);
            if (board[index] != '\0') return;

            // Ход игрока
            MakeMove(index, 'X');

            // Проверка победы/ничьи
            if (CheckEnd()) return;

            // Ход компьютера
            playerTurn = false;
            StatusText.Text = "Ход компьютера: O";
            ComputerMove();
            playerTurn = true;
            StatusText.Text = "Ваш ход: X";

            CheckEnd();
        }

        private void MakeMove(int index, char mark)
        {
            board[index] = mark;
            var btn = GetButtons()[index];
            btn.Content = mark.ToString();
            btn.IsEnabled = false;
        }

        private bool CheckEnd()
        {
            var winner = GetWinner();
            if (winner == 'X')
            {
                gameOver = true;
                OnPlayerWin();
                return true;
            }
            if (winner == 'O')
            {
                gameOver = true;
                OnPlayerLose();
                return true;
            }
            if (IsBoardFull())
            {
                gameOver = true;
                OnDraw();
                return true;
            }
            return false;
        }

        private char GetWinner()
        {
            int[][] lines = new[]
            {
                new[]{0,1,2}, new[]{3,4,5}, new[]{6,7,8},
                new[]{0,3,6}, new[]{1,4,7}, new[]{2,5,8},
                new[]{0,4,8}, new[]{2,4,6}
            };

            foreach (var line in lines)
            {
                char a = board[line[0]], b = board[line[1]], c = board[line[2]];
                if (a != '\0' && a == b && b == c) return a;
            }
            return '\0';
        }

        private bool IsBoardFull() => board.All(c => c != '\0');

        private void ComputerMove()
        {
            // 1) Выиграть, если возможно
            int winIdx = FindBestIndex('O');
            if (winIdx != -1) { MakeMove(winIdx, 'O'); return; }

            // 2) Заблокировать игрока
            int blockIdx = FindBestIndex('X');
            if (blockIdx != -1) { MakeMove(blockIdx, 'O'); return; }

            // 3) Середина
            if (board[4] == '\0') { MakeMove(4, 'O'); return; }

            // 4) Углы
            int[] corners = { 0, 2, 6, 8 };
            foreach (var i in corners) if (board[i] == '\0') { MakeMove(i, 'O'); return; }

            // 5) Любая свободная
            for (int i = 0; i < 9; i++)
                if (board[i] == '\0') { MakeMove(i, 'O'); return; }
        }

        private int FindBestIndex(char mark)
        {
            int[][] lines = new[]
            {
                new[]{0,1,2}, new[]{3,4,5}, new[]{6,7,8},
                new[]{0,3,6}, new[]{1,4,7}, new[]{2,5,8},
                new[]{0,4,8}, new[]{2,4,6}
            };

            foreach (var line in lines)
            {
                var a = board[line[0]];
                var b = board[line[1]];
                var c = board[line[2]];

                int emptyCount = 0, emptyIndex = -1;
                int markCount = 0;

                for (int k = 0; k < 3; k++)
                {
                    if (board[line[k]] == '\0') { emptyCount++; emptyIndex = line[k]; }
                    if (board[line[k]] == mark) markCount++;
                }

                if (markCount == 2 && emptyCount == 1) return emptyIndex;
            }
            return -1;
        }

        private void OnPlayerWin()
        {
            DisableBoard();
            string code = GeneratePromoCode();
            ResultText.Text = "Победа! Промокод выдан.";
            ResultText.Visibility = Visibility.Visible;

            PromoCodeText.Text = code;
            PromoBorder.Visibility = Visibility.Visible;

            RestartBtn.Visibility = Visibility.Visible;
            NewGameBtn.Visibility = Visibility.Collapsed;

            _ = SendTelegramMessageAsync($"Победа! Промокод выдан: {code}");
            HighlightWinLines('X');
        }

        private void OnPlayerLose()
        {
            DisableBoard();
            ResultText.Text = "Проигрыш. Сыграем ещё раз?";
            ResultText.Visibility = Visibility.Visible;

            PromoBorder.Visibility = Visibility.Collapsed;
            RestartBtn.Visibility = Visibility.Visible;
            NewGameBtn.Visibility = Visibility.Collapsed;

            _ = SendTelegramMessageAsync("Проигрыш");
            HighlightWinLines('O');
        }

        private void OnDraw()
        {
            DisableBoard();
            ResultText.Text = "Ничья. Попробуем снова?";
            ResultText.Visibility = Visibility.Visible;

            PromoBorder.Visibility = Visibility.Collapsed;
            RestartBtn.Visibility = Visibility.Visible;
            NewGameBtn.Visibility = Visibility.Collapsed;

            _ = SendTelegramMessageAsync("Ничья");
        }

        private void DisableBoard()
        {
            foreach (var btn in GetButtons()) btn.IsEnabled = false;
        }

        private void Restart_Click(object sender, RoutedEventArgs e) => NewGame();

        private string GeneratePromoCode()
        {
            var rng = new Random();
            var sb = new StringBuilder(5);
            for (int i = 0; i < 5; i++) sb.Append(rng.Next(0, 10));
            return sb.ToString();
        }

        // Telegram: отправка сообщения
        private async Task SendTelegramMessageAsync(string text)
        {
            try
            {
                using var client = new HttpClient();
                var url = $"https://api.telegram.org/bot{BotToken}/sendMessage";
                var payload = new
                {
                    chat_id = ChatId,
                    text = text
                };
                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, content);
                // Можно логировать response.IsSuccessStatusCode при необходимости
            }
            catch (Exception ex)
            {
                // Без падения UI: мягко игнорируем, при желании — лог.
                Console.WriteLine(ex.Message);
            }
        }

        // Подсветка выигрышной линии (мягкая визуальная обратная связь)
        private void HighlightWinLines(char winner)
        {
            int[][] lines = new[]
            {
                new[]{0,1,2}, new[]{3,4,5}, new[]{6,7,8},
                new[]{0,3,6}, new[]{1,4,7}, new[]{2,5,8},
                new[]{0,4,8}, new[]{2,4,6}
            };
            var buttons = GetButtons();
            foreach (var line in lines)
            {
                char a = board[line[0]], b = board[line[1]], c = board[line[2]];
                if (a != '\0' && a == b && b == c && a == winner)
                {
                    foreach (var idx in line)
                    {
                        buttons[idx].BorderBrush = FindResource("Primary") as System.Windows.Media.Brush;
                        buttons[idx].Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(247, 244, 251));
                    }
                }
            }
        }
    }
}
