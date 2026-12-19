using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using ExamSeatPlanner.Models;
using ExamSeatPlanner.Services;

namespace ExamSeatPlanner.Helpers
{
    public static class UiHelper
    {
        /// <summary>Reloads the exam list of a combo box (keeps the selection). Does nothing when the list is unchanged,
        /// so MDI windows always show newly added exams without losing the user's work.</summary>
        public static void RefreshExams(ComboBox cmb)
        {
            List<Exam> fresh = ExamRepository.GetExams();
            var current = cmb.DataSource as List<Exam>;
            if (current != null && current.Select(e => e.ToString()).SequenceEqual(fresh.Select(e => e.ToString()))
                && current.Select(e => e.ExamId).SequenceEqual(fresh.Select(e => e.ExamId))) return;

            var sel = cmb.SelectedItem as Exam;
            int keep = sel == null ? 0 : sel.ExamId;
            cmb.DataSource = fresh;
            Exam match = fresh.FirstOrDefault(e => e.ExamId == keep);
            if (match != null) cmb.SelectedItem = match;
        }
    }
}
