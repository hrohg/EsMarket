using System;
using System.ComponentModel.DataAnnotations;

namespace ES.Data.Models.Analysis
{

    [Serializable]
    public class ActiveProductDataModel
    {
        /// <summary>
        /// Product Id
        /// </summary>
        public Guid PId { get; set; }
        /// <summary>
        /// Analyze date
        /// </summary>
        public DateTime? Date { get; set; }
        public Guid? ProviderId { get; set; }
        public bool IsOverStock { get; set; }
        public bool IsSlowMoving { get; set; }
        public ActiveProductDataModel()
        {

        }
    }
    [Serializable]
    public class AnalysisProductDataModel
    {
        /// <summary>
        /// Product Id
        /// </summary>
        public Guid PId { get; set; }
        /// <summary>
        /// Analyze date
        /// </summary>
        public DateTime StartDate { get; set; }
        public DateTime Date { get; set; }
        public short Key { get; set; }
        public short Type { get; set; }
        public decimal OldValue { get; set; }
        public decimal Value { get; set; }
        public double Coefficient { get; set; }
        public decimal ExpectedValue { get; set; }

        public AnalysisProductDataModel()
        {

        }

    }
    [Flags]
    public enum AnalysisProductKeysEnum
    {
        [Display(Name = "Periodicaly")]
        Periodicaly = 1,
        LastYear = 2,
        LastMonth = 4,
        LastWeek = 8,
        LastDay = 16
    }
    [Flags]
    public enum AnalysisProductTypeEnum
    {
        Sale = 1,
        Purchase = 2,
    }
}
