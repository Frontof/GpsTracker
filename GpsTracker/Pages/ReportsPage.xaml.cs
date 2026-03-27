using GpsTracker.Data.ContextDB;
using iTextSharp.text.pdf;
using iTextSharp.text;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Paragraph = iTextSharp.text.Paragraph;

namespace GpsTracker.Pages
{
    /// <summary>
    /// Логика взаимодействия для ReportsPage.xaml
    /// </summary>
    public partial class ReportsPage : Page
    {
        public ReportsPage()
        {
            InitializeComponent();
            DpStart.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DpEnd.SelectedDate = DateTime.Now;
        }

        private void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            LoadReportData();
        }

        private void LoadReportData()
        {
            DateTime start = DpStart.SelectedDate ?? DateTime.MinValue;
            DateTime end = DpEnd.SelectedDate ?? DateTime.MaxValue;
            end = end.Date.AddDays(1).AddTicks(-1);

            using (var db = new GeoTrackerDBFullEntities())
            {
                try
                {
                    var tasksReport = db.Tasks
                        .Where(t => t.TaskDate >= start && t.TaskDate <= end)
                        .Select(t => new {
                            Название = t.TaskTitle,
                            Статус = t.TaskStatuses.TaskStatusTitle,
                            Дата = t.TaskDate,
                            Тип = t.TaskTypes.TaskTypeTitle
                        }).ToList();

                    DgTasksReport.ItemsSource = tasksReport;

                    var timeReport = db.UserPoint
                        .Where(p => p.UserPointDate >= start && p.UserPointDate <= end)
                        .GroupBy(p => new {
                            p.UserID,
                            DateOnly = DbFunctions.TruncateTime(p.UserPointDate)
                        })
                        .Select(g => new {
                            Сотрудник = g.FirstOrDefault().Users.UserLastName + " " + g.FirstOrDefault().Users.UserFirstName,
                            Дата = g.Key.DateOnly,
                            ТочекЗаДень = g.Count(),
                            ПерваяАктивность = g.Min(p => p.UserPointDate),
                            ПоследняяАктивность = g.Max(p => p.UserPointDate)
                        }).ToList();

                    DgTimeReport.ItemsSource = timeReport;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при формировании данных: " + ex.Message);
                }
            }
        }

        private void BtnExportPDF_Click(object sender, RoutedEventArgs e)
        {
            if (DgTasksReport.Items.Count == 0 && DgTimeReport.Items.Count == 0)
            {
                MessageBox.Show("Сначала сформируйте отчет!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "PDF документы (*.pdf)|*.pdf";
            saveFileDialog.Title = "Сохранить отчет как PDF";
            saveFileDialog.FileName = $"Отчет_Мониторинга_{DateTime.Now:yyyyMMdd}";

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    CreateActualPdf(saveFileDialog.FileName);
                    MessageBox.Show($"Отчет успешно сохранен в формате PDF!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка генерации PDF: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Метод для создания НАСТОЯЩЕГО PDF файла
        private void CreateActualPdf(string filePath)
        {
            // Создаем документ (A4)
            Document doc = new Document(PageSize.A4, 25, 25, 30, 30);

            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                PdfWriter writer = PdfWriter.GetInstance(doc, fs);
                doc.Open();

                // Настройка шрифтов для поддержки КИРИЛЛИЦЫ
                // Используем системный шрифт, так как iText по умолчанию не знает русский
                string fontPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "ARIAL.TTF");
                BaseFont bf = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                Font fontTitle = new Font(bf, 18, Font.BOLD);
                Font fontHeader = new Font(bf, 12, Font.BOLD);
                Font fontNormal = new Font(bf, 10, Font.NORMAL);

                // Заголовок
                doc.Add(new Paragraph("АНАЛИТИЧЕСКИЙ ОТЧЕТ GPS TRACKER", fontTitle));
                doc.Add(new Paragraph($"Период: {DpStart.SelectedDate:dd.MM.yyyy} - {DpEnd.SelectedDate:dd.MM.yyyy}", fontNormal));
                doc.Add(new Paragraph($"Дата создания: {DateTime.Now:dd.MM.yyyy HH:mm}", fontNormal));
                doc.Add(new Paragraph(" ")); // Пустая строка

                // Таблица задач
                doc.Add(new Paragraph("1. Выполненные задачи", fontHeader));
                doc.Add(new Paragraph(" "));
                PdfPTable tableTasks = new PdfPTable(3); // 3 колонки
                tableTasks.WidthPercentage = 100;

                tableTasks.AddCell(new PdfPCell(new Phrase("Дата", fontHeader)));
                tableTasks.AddCell(new PdfPCell(new Phrase("Название", fontHeader)));
                tableTasks.AddCell(new PdfPCell(new Phrase("Статус", fontHeader)));

                foreach (var item in DgTasksReport.Items)
                {
                    dynamic d = item;
                    tableTasks.AddCell(new Phrase($"{d.Дата:dd.MM.yyyy}", fontNormal));
                    tableTasks.AddCell(new Phrase($"{d.Название}", fontNormal));
                    tableTasks.AddCell(new Phrase($"{d.Статус}", fontNormal));
                }
                doc.Add(tableTasks);

                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph("2. Активность сотрудников", fontHeader));
                doc.Add(new Paragraph(" "));

                PdfPTable tableUsers = new PdfPTable(3);
                tableUsers.WidthPercentage = 100;

                tableUsers.AddCell(new PdfPCell(new Phrase("Сотрудник", fontHeader)));
                tableUsers.AddCell(new PdfPCell(new Phrase("Дата", fontHeader)));
                tableUsers.AddCell(new PdfPCell(new Phrase("Кол-во точек", fontHeader)));

                foreach (var item in DgTimeReport.Items)
                {
                    dynamic d = item;
                    tableUsers.AddCell(new Phrase($"{d.Сотрудник}", fontNormal));
                    tableUsers.AddCell(new Phrase($"{d.Дата:dd.MM.yyyy}", fontNormal));
                    tableUsers.AddCell(new Phrase($"{d.ТочекЗаДень}", fontNormal));
                }
                doc.Add(tableUsers);

                doc.Close();
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack) NavigationService.GoBack();
        }
    }
}
