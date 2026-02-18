
namespace DuckMarket.Models;

public class ValidationResult
{
	public bool IsValid { get; set; }

	public string Message { get; set; }

	public static ValidationResult Success()
	{
		return new ValidationResult
		{
			IsValid = true,
			Message = ""
		};
	}

	public static ValidationResult Error(string message)
	{
		return new ValidationResult
		{
			IsValid = false,
			Message = message
		};
	}
}
