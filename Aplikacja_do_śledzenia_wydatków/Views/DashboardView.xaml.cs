using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data.SQLite;
using Aplikacja_do_sledzenia_wydatkow.Models;
using Aplikacja_do_sledzenia_wydatkow.Models;
using Aplikacja_do_sledzenia_wydatkow.Services;
using Aplikacja_do_sledzenia_wydatkow.Services;
using Aplikacja_do_sledzenia_wydatkow.Views;
using System.Windows.Media;
using System.IO;

namespace Aplikacja_do_sledzenia_wydatkow.Views
{
    public partial class DashboardView : Window
    {
        private readonly int _userId;
        private List<ExpenseDisplayModel> _expenses = new();
        private decimal monthlyBudget = 2000m;

        public DashboardView(int userId)
        {
            InitializeComponent();
            _userId = userId;
            LoadExpenses();
            LoadCategories();
        }

        private void ShowChart_Click(object sender, RoutedEventArgs e)
        {
            var chart = new ChartView(_userId);
            chart.ShowDialog(); // dzia³a tylko jeœli ChartView dziedziczy po Window
        }

        private void LoadExpenses()
        {
            var expenses = new List<ExpenseDisplayModel>();

            using (var connection = new SQLiteConnection(DatabaseService.ConnectionString))
            {
                connection.Open();

                string query = @"
        SELECT e.Id, e.Amount, e.Date, e.Description, c.Name 
        FROM Expenses e
        LEFT JOIN Categories c ON e.CategoryId = c.Id
        WHERE e.UserId = @userId";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@userId", _userId);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            expenses.Add(new ExpenseDisplayModel
                            {
                                Id = reader.GetInt32(0),
                                Amount = reader.GetDouble(1),
                                Date = DateTime.Parse(reader.GetString(2)), // upewnij siê ¿e w bazie jest tekst!
                                Description = reader.GetString(3),
                                Category = reader.IsDBNull(4) ? "Brak kategorii" : reader.GetString(4)
                            });
                        }
                    }
                }
                _expenses = expenses;
                ExpenseListView.ItemsSource = _expenses;

                TotalAmountText.Text = _expenses.Sum(e => e.Amount).ToString("0.00") + " z³";
                EntryCountText.Text = _expenses.Count.ToString();

                if (_expenses.Any())
                {
                    var days = (_expenses.Max(e => e.Date) - _expenses.Min(e => e.Date)).TotalDays + 1;
                    var average = _expenses.Sum(e => e.Amount) / days;
                    DailyAverageText.Text = $"{average:0.00} z³";
                }
                else
                {
                    DailyAverageText.Text = "0 z³";
                }
            }

            _expenses = expenses;
            ExpenseListView.ItemsSource = _expenses;
            UpdateBudgetProgress();
        }

        private void LoadCategories()
        {
            var categories = _expenses
                .Select(e => e.Category)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .ToList();

            CategoryFilterComboBox.ItemsSource = categories;
        }

        private void AddExpenseButton_Click(object sender, RoutedEventArgs e)
        {
            var addView = new AddExpenseView(_userId);
            addView.ShowDialog();
            LoadExpenses();
            LoadCategories();
        }

        private void ExpenseListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ExpenseListView.SelectedItem is ExpenseDisplayModel selectedExpense)
            {
                var fullExpense = DatabaseService.GetExpenseById(selectedExpense.Id);
                var editView = new EditExpenseView(fullExpense, _userId);
                editView.ShowDialog();
                LoadExpenses();
            }
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedCategory = CategoryFilterComboBox.Text?.Trim();
            DateTime? from = FromDatePicker.SelectedDate;
            DateTime? to = ToDatePicker.SelectedDate;

            var filtered = _expenses.Where(exp =>
                (string.IsNullOrWhiteSpace(selectedCategory) || exp.Category == selectedCategory) &&
                (!from.HasValue || exp.Date >= from.Value) &&
                (!to.HasValue || exp.Date <= to.Value)).ToList();

            ExpenseListView.ItemsSource = filtered;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddExpenseView(_userId);
            addWindow.ShowDialog();
            LoadExpenses();
            LoadCategories();
        }

        private void DeleteExpense_Click(object sender, RoutedEventArgs e)
        {
            if (ExpenseListView.SelectedItem is ExpenseDisplayModel expenseToDelete)
            {
                if (MessageBox.Show("Czy na pewno chcesz usun¹æ ten wydatek?", "Potwierdzenie", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    DatabaseService.DeleteExpense(expenseToDelete.Id);
                    LoadExpenses();
                    LoadCategories();
                }
            }
            else
            {
                MessageBox.Show("Nie wybrano ¿adnego wydatku do usuniêcia.", "B³¹d", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new LoginView();
            loginWindow.Show();
            this.Close();
        }
        private void SetBudget_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(MonthlyBudgetTextBox.Text, out decimal budget))
            {
                monthlyBudget = budget;
                UpdateBudgetProgress();
            }
            else
            {
                MessageBox.Show("WprowadŸ poprawn¹ kwotê bud¿etu.");
            }
        }

        private void UpdateBudgetProgress()
        {
            var currentMonthExpenses = _expenses
                .Where(e => e.Date.Month == DateTime.Now.Month && e.Date.Year == DateTime.Now.Year)
                .ToList();

            decimal total = currentMonthExpenses.Sum(e => (decimal)e.Amount);
            double percent = (double)(total / monthlyBudget) * 100;

            BudgetProgressBar.Value = Math.Min(percent, 100);

            if (total > monthlyBudget)
            {
                BudgetProgressBar.Foreground = Brushes.Red;
                BudgetInfoTextBlock.Text = $" Przekroczono bud¿et! ({total:0.00} z³ / {monthlyBudget:0.00} z³)";
                BudgetInfoTextBlock.Foreground = Brushes.Red;
            }
            else
            {
                BudgetProgressBar.Foreground = Brushes.Green;
                BudgetInfoTextBlock.Text = $" Wydano ({total:0.00} z³) z {monthlyBudget:0.00} z³";
                BudgetInfoTextBlock.Foreground = Brushes.Black;
            }
        }

        private void ExportToCsv_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "wydatki.csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var lines = new List<string>
            {
                "Kwota,Kategoria,Data,Opis"
            };

                    foreach (var exp in ExpenseListView.Items.OfType<ExpenseDisplayModel>())
                    {
                        string line = $"{exp.Amount},{exp.Category},{exp.Date:yyyy-MM-dd},{exp.Description}";
                        lines.Add(line);
                    }

                    File.WriteAllLines(saveFileDialog.FileName, lines);
                    MessageBox.Show("Eksport zakoñczony sukcesem!", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Wyst¹pi³ b³¹d: {ex.Message}", "B³¹d", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportToPdf_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = "wydatki",
                DefaultExt = ".pdf",
                Filter = "PDF files (*.pdf)|*.pdf"
            };

            if (dialog.ShowDialog() == true)
            {
                var document = new PdfSharp.Pdf.PdfDocument();
                document.Info.Title = "Lista wydatków";

                var page = document.AddPage();
                var gfx = PdfSharp.Drawing.XGraphics.FromPdfPage(page);
                var font = new PdfSharp.Drawing.XFont("Verdana", 10, PdfSharp.Drawing.XFontStyle.Regular);

                double y = 40;

                // Nag³ówek
                gfx.DrawString("Kwota | Kategoria | Data | Opis", font, PdfSharp.Drawing.XBrushes.Black, new PdfSharp.Drawing.XPoint(40, y));
                y += 20;

                foreach (var expense in ExpenseListView.Items.OfType<ExpenseDisplayModel>())
                {
                    string line = $"{expense.Amount} | {expense.Category} | {expense.Date:yyyy-MM-dd} | {expense.Description}";
                    gfx.DrawString(line, font, PdfSharp.Drawing.XBrushes.Black, new PdfSharp.Drawing.XPoint(40, y));
                    y += 20;
                    if (y > page.Height - 40)
                    {
                        page = document.AddPage();
                        gfx = PdfSharp.Drawing.XGraphics.FromPdfPage(page);
                        y = 40;
                    }
                }

                document.Save(dialog.FileName);
                MessageBox.Show("Zapisano plik PDF.");
            }
        }
    }

}
