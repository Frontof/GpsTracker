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
                    // 1. Выполненные задачи с участниками
                    var tasksReport = db.Tasks
                        .Where(t => t.TaskDate >= start && t.TaskDate <= end && t.TaskStatusID == 1)
                        .ToList() // Выгружаем в память для формирования строки имен
                        .Select(t => new {
                            Дата = t.TaskDate,
                            Название = t.TaskTitle,
                            Тип = t.TaskTypes.TaskTypeTitle,
                            Сотрудники = string.Join(", ", t.TaskUsers.Select(tu => tu.Users.UserLastName + " " + tu.Users.UserFirstName))
                        }).ToList();

                    DgTasksReport.ItemsSource = tasksReport;

                    // 2. Время на задачах (остается без изменений)
                    var timeReport = db.UserPoint
                        .Where(p => p.UserPointDate >= start && p.UserPointDate <= end)
                        .Select(p => new {
                            Сотрудник = p.Users.UserLastName + " " + p.Users.UserFirstName,
                            Дата = p.UserPointDate,
                            Время = p.UserPointTime
                        }).ToList();

                    DgTimeReport.ItemsSource = timeReport;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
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

        // Создания PDF файла
        private void CreateActualPdf(string filePath)
        {
            Document doc = new Document(PageSize.A4, 25, 25, 30, 30);
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();

                // Шрифты
                string fontPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "ARIAL.TTF");
                BaseFont bf = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                Font fontTitle = new Font(bf, 18, Font.BOLD);
                Font fontHeader = new Font(bf, 12, Font.BOLD);
                Font fontNormal = new Font(bf, 10, Font.NORMAL);
                Font fontBold = new Font(bf, 10, Font.BOLD);
                Font fontTableHead = new Font(bf, 10, Font.BOLD, BaseColor.WHITE);

                // --- ШАПКА ---
                doc.Add(new Paragraph("АНАЛИТИЧЕСКИЙ ОТЧЕТ GPS TRACKER", fontTitle));
                doc.Add(new Paragraph($"Период: {DpStart.SelectedDate:dd.MM.yyyy} - {DpEnd.SelectedDate:dd.MM.yyyy}", fontNormal));
                doc.Add(new Paragraph($"Дата создания: {DateTime.Now:dd.MM.yyyy HH:mm}", fontNormal));
                doc.Add(new Paragraph(" "));

                // --- КРАТКАЯ СВОДКА ---
                var totalTasks = DgTasksReport.Items.Count;
                var totalTime = DgTimeReport.Items.Cast<dynamic>().Sum(x => (double)x.Время);

                doc.Add(new Paragraph("КРАТКАЯ СВОДКА", fontHeader));
                doc.Add(new Paragraph($"• Всего закрытых задач: {totalTasks}", fontNormal));
                doc.Add(new Paragraph($"• Суммарное время на задачах: {totalTime:F2} мин.", fontNormal));
                doc.Add(new Paragraph(" "));

                PdfPCell CreateHeaderCell(string text)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(text, fontTableHead));
                    cell.BackgroundColor = BaseColor.GRAY;
                    cell.HorizontalAlignment = Element.ALIGN_CENTER;
                    cell.Padding = 5;
                    return cell;
                }

                // --- 1. Таблица выполненных задач ---
                doc.Add(new Paragraph("1. Выполненные задачи", fontHeader));
                doc.Add(new Paragraph(" "));
                PdfPTable tableTasks = new PdfPTable(4);
                tableTasks.WidthPercentage = 100;
                tableTasks.AddCell(CreateHeaderCell("Дата"));
                tableTasks.AddCell(CreateHeaderCell("Название"));
                tableTasks.AddCell(CreateHeaderCell("Тип"));
                tableTasks.AddCell(CreateHeaderCell("Сотрудники"));

                foreach (var item in DgTasksReport.Items)
                {
                    dynamic d = item;
                    tableTasks.AddCell(new PdfPCell(new Phrase($"{d.Дата:dd.MM.yyyy}", fontNormal)));
                    tableTasks.AddCell(new PdfPCell(new Phrase($"{d.Название}", fontNormal)));
                    tableTasks.AddCell(new PdfPCell(new Phrase($"{d.Тип}", fontNormal)));
                    tableTasks.AddCell(new PdfPCell(new Phrase($"{d.Сотрудники}", fontNormal)));
                }
                doc.Add(tableTasks);

                // --- 2. Таблица времени (с итоговой строкой) ---
                doc.Add(new Paragraph("\n2. Время на задачах (по месяцам)", fontHeader));
                doc.Add(new Paragraph(" "));

                PdfPTable tableUsers = new PdfPTable(3);
                tableUsers.WidthPercentage = 100;
                tableUsers.AddCell(CreateHeaderCell("Сотрудник"));
                tableUsers.AddCell(CreateHeaderCell("Месяц"));
                tableUsers.AddCell(CreateHeaderCell("Сумма времени (мин)"));

                var monthlyReportData = DgTimeReport.Items.Cast<dynamic>()
                    .GroupBy(d => new { Сотрудник = (string)d.Сотрудник, Месяц = ((DateTime)d.Дата).ToString("MM.yyyy") })
                    .OrderBy(g => g.Key.Месяц)
                    .Select(g => new { g.Key.Сотрудник, g.Key.Месяц, СуммаВремя = g.Sum(x => (double)x.Время) })
                    .ToList();

                foreach (var item in monthlyReportData)
                {
                    tableUsers.AddCell(new PdfPCell(new Phrase(item.Сотрудник, fontNormal)));
                    tableUsers.AddCell(new PdfPCell(new Phrase(item.Месяц, fontNormal)));
                    tableUsers.AddCell(new PdfPCell(new Phrase(item.СуммаВремя.ToString("F2"), fontNormal)));
                }

                // Строка ИТОГО
                PdfPCell cellTotal = new PdfPCell(new Phrase("ИТОГО ЗА ПЕРИОД", fontBold));
                cellTotal.Colspan = 2; // Объединяем ячейки
                cellTotal.HorizontalAlignment = Element.ALIGN_RIGHT;
                tableUsers.AddCell(cellTotal);
                tableUsers.AddCell(new PdfPCell(new Phrase(totalTime.ToString("F2"), fontBold)));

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
