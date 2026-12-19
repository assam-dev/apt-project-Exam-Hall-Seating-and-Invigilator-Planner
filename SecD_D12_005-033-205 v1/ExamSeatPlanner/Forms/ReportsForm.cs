using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;
using ExamSeatPlanner.Helpers;
using ExamSeatPlanner.Models;
using ExamSeatPlanner.Services;

namespace ExamSeatPlanner.Forms
{
    /// <summary>Advanced feature: automated report / receipt generation (on-screen, print preview, HTML export).</summary>
    public class ReportsForm : Form
    {
        private readonly ComboBox cmbExam = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 480 };
        private readonly RichTextBox rtb = new RichTextBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9F), ReadOnly = true, BackColor = Color.White, WordWrap = false };
        private string[] printLines = new string[0];
        private int printIndex;

        public ReportsForm()
        {
            Text = "Reports & Slips";
            Size = new Size(1000, 650);
            Font = new Font("Segoe UI", 9F);

            var top = new Panel { Dock = DockStyle.Top, Height = 84 };
            top.Controls.Add(new Label { Text = "Exam:", Location = new Point(10, 14), AutoSize = true });
            cmbExam.Location = new Point(55, 10);
            top.Controls.Add(cmbExam);

            var flow = new FlowLayoutPanel { Location = new Point(8, 42), Size = new Size(960, 38), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            flow.Controls.Add(Btn("Refresh", (s, e) => Preview()));
            flow.Controls.Add(Btn("Print Preview", (s, e) => PrintPreview()));
            flow.Controls.Add(Btn("Export Full Report (HTML)", (s, e) => Export("report", ReportService.BuildHtmlReport), 180));
            flow.Controls.Add(Btn("Student Seat Slips (HTML)", (s, e) => Export("student_slips", ReportService.BuildStudentSlipsHtml), 180));
            flow.Controls.Add(Btn("Invigilator Duty Slips (HTML)", (s, e) => Export("duty_slips", ReportService.BuildInvigilatorSlipsHtml), 190));
            top.Controls.Add(flow);

            Controls.Add(rtb);
            Controls.Add(top);

            cmbExam.SelectedIndexChanged += (s, e) => Preview();
            Load += (s, e) => ErrorHelper.Guard(() => cmbExam.DataSource = ExamRepository.GetExams());
            Activated += (s, e) => ErrorHelper.Guard(() => { UiHelper.RefreshExams(cmbExam); Preview(); });
        }

        private static Button Btn(string text, EventHandler click, int width = 110)
        {
            var b = new Button { Text = text, Width = width, Height = 30 };
            b.Click += click;
            return b;
        }

        private int ExamId { get { var ex = cmbExam.SelectedItem as Exam; return ex == null ? 0 : ex.ExamId; } }

        private void Preview()
        {
            if (ExamId == 0) return;
            ErrorHelper.Guard(() => rtb.Text = ReportService.BuildTextReport(ExamId));
        }

        private void PrintPreview()
        {
            if (ExamId == 0) return;
            printLines = rtb.Text.Replace("\r", "").Split('\n');
            printIndex = 0;
            var doc = new PrintDocument();
            doc.DocumentName = "Seating Plan";
            doc.PrintPage += OnPrintPage;
            using (var dlg = new PrintPreviewDialog { Document = doc, Width = 900, Height = 700 })
                dlg.ShowDialog(this);
        }

        private void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            using (var font = new Font("Courier New", 9F))
            {
                float lineH = font.GetHeight(e.Graphics);
                float y = e.MarginBounds.Top;
                while (printIndex < printLines.Length && y + lineH < e.MarginBounds.Bottom)
                {
                    e.Graphics.DrawString(printLines[printIndex], font, Brushes.Black, e.MarginBounds.Left, y);
                    y += lineH;
                    printIndex++;
                }
                e.HasMorePages = printIndex < printLines.Length;
            }
        }

        private void Export(string baseName, Func<int, string> builder)
        {
            if (ExamId == 0) return;
            ErrorHelper.Guard(() =>
            {
                using (var dlg = new SaveFileDialog { Filter = "HTML file (*.html)|*.html", FileName = baseName + "_" + ((Exam)cmbExam.SelectedItem).CourseCode + ".html" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllText(dlg.FileName, builder(ExamId), System.Text.Encoding.UTF8);
                    if (MessageBox.Show("Saved. Open it now? (Use the browser's Print > Save as PDF to print.)", "Export", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Process.Start(dlg.FileName);
                }
            });
        }
    }
}
