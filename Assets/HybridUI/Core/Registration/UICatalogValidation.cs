using System.Collections.Generic;
using System.Text;

namespace HybridUI.Core
{
    // Result of UICatalog.Validate: every problem found in one pass.
    public sealed class UICatalogValidation
    {
        private readonly List<UICatalogProblem> m_Problems;

        internal UICatalogValidation(List<UICatalogProblem> problems)
        {
            m_Problems = problems;
        }

        public IReadOnlyList<UICatalogProblem> Problems
        {
            get
            {
                return m_Problems;
            }
        }

        public bool IsValid
        {
            get
            {
                return m_Problems.Count == 0;
            }
        }

        public bool Has(UICatalogProblemKind kind)
        {
            foreach (UICatalogProblem problem in m_Problems)
            {
                if (problem.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            if (IsValid)
            {
                return "HybridUI catalog is valid.";
            }

            StringBuilder report = new StringBuilder();
            report.Append("HybridUI catalog has ").Append(m_Problems.Count).Append(" problem(s):");
            foreach (UICatalogProblem problem in m_Problems)
            {
                report.Append("\n- ").Append(problem.ToString());
            }

            return report.ToString();
        }
    }
}
