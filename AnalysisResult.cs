using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace analyzer
{
    public class AnalysisResult
    {
        public string Criterion { get; set; }
        public string Result { get; set; }
        public int Score { get; set; }
        public int Count { get; set; }
        public string Details { get; set; }

        public AnalysisResult(
             string criterion,
             string result,
             int score,
             int count = 0,
             string details = "")
        {
            Criterion = criterion;
            Result = result;
            Score = score;
            Count = count;
            Details = details;
        }
    }
}
