namespace PayLink.Application.Common.Exceptions;

public sealed class BillerInquiryFailedException : Exception
{
    public BillerInquiryFailedException(string message) : base(message)
    {
    }
}
