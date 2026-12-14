using System;

namespace ExamSeatPlanner.Helpers
{
    /// <summary>Thrown when user input fails a validation rule.</summary>
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}
