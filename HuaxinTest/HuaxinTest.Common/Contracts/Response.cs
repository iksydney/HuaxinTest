using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Lafarge.TemplateService.Common.Contracts
{
    public enum ResultType
    {
        [Description("Success")]
        Success = 1,
        [Description("Error")]
        Error = 2,
        [Description("ValidationError")]
        ValidationError = 3,
        [Description("Warning")]
        Warning = 4,
        [Description("CustomerInformation")]
        CustomerInformation = 5,
        [Description("Empty")]
        Empty = 6,
        [Description("Failed")]
        Failed,
        [Description("Request was successful")]
        Ok = 0,
        [Description("No record found")]
        NotFound = 2,
        [Description("Authentication failed. Please try again with the right credentials")]
        AuthorizationError = 4,

        [Description("Duplicate transaction. Please try again in 5 minutes")]
        RepeatedTransaction,

        [Description("Invalid account details. Please try again")]
        InvalidAccountNumber,

        [Description("Please enter the OTP sent to you")]
        OTPRequired,

        [Description("Invalid OTP. Please enter the four digits code sent to you")]
        InvalidOTP,

        [Description("Incorrect PIN. Please try again")]
        InvalidPIN,

        [Description("Invalid card details. Please try again")]
        InvalidCardValue,

        [Description("Invalid hardware token. Please try again")]
        InvalidHardTokenValue,

        [Description("Invalid Biometric, please try again")]
        InvalidFingerPrintValue,

        [Description("Your PIN is locked, click on reset Transaction PIN to unlock.")]
        PinLocked,

        [Description("Payment has been previously processed")]
        DuplicateRecord,

        [Description("Platform limit exceeded")]
        ChannelLimitExceeded,

        [Description("You have only # left out of your daily platform limit.Please try a transaction that does not exceed that amount.")]
        CustomerLimitExceeded,

        [Description("Platform limit exceeded")]
        MissingChallenge,

        [Description("Duplicate Account details")]
        DuplicateAccountDetails,

        [Description("Transaction is in progress")]
        Processing,

        [Description("2FA limit exceeded")]
        ChallengeLimitExceeded,

        [Description("Transaction Initiated")]
        ApprovalInitiated,

        [Description("Processing Error")]
        ProcessingError
    }
    public enum APIResponseCode
    {
        Generic_Error = 99,
        [Description("00")] Success = 00,
        [Description("96")] InvalidUser = 96,
        [Description("97")] InActiveUser = 97,
        [Description("98")] Unauthorized = 98,
        [Description("95")] PinMismatch = 95,
        [Description("94")] PinConditionNotMet = 94,
        [Description("92")] PinUpdateError = 92,
        [Description("91")] Exception = 91,
        [Description("90")] PinCreationError = 90,
        [Description("89")] PinResetError = 89,
        [Description("88")] PinVerificationFailed = 88,
        [Description("87")] PinOtpVerificationFailed = 87,
        [Description("GZ88")] USER_NOT_FOUND = 88,
        [Description("GZ89")] CustomerNotFound = 89,
        [Description("GZ90")] REQUIRED_VALUE_NOT_SUPPLIED = 90,
        [Description("GZ91")] TOKEN_CREATION_FAILED = 91,
        DUPLICATE_POINTS = 92,
        POINT_BALANCE_NOT_FOUND = 93,
        ERROR_UPDATING_POINT = 94
    }
    public class Response<T>
    {
        public bool HasResult
        {
            get
            {
                return Result != null;
            }
        }
        public T Result { get; set; }
        public ResultType ResultType { get; set; }
        public string Message { get; set; }
        //public ImmutableList<string> ValidationMessages { get; set; }

        public bool Successful
        {
            get
            {
                return ResultType == ResultType.Success || ResultType == ResultType.Warning;
            }
        }
        //public APIResponseCode ErrorCode { get; set; }
        //public bool ExceptionThrown { get; set; }

        public static Response<T> Success(T result, string message = "Successful")
        {
            var response = new Response<T>
            {
                ResultType = ResultType.Success,
                Result = result,
                Message = message
            };
            return response;
        }

        public static Response<T> Failed(string errorMessage)
        {
            var response = new Response<T> { ResultType = ResultType.Error, Message = errorMessage };

            return response;
        }

        public static Response<T> Failed(string errorMessage, APIResponseCode errorCode)
        {
            var response = new Response<T> { ResultType = ResultType.Error, Message = errorMessage };

            return response;
        }

        public static Response<T> ValidationError(IEnumerable<ValidationResult> validationMessages)
        {
            var response = new Response<T>
            {
                ResultType = ResultType.ValidationError,
                Message = validationMessages?.FirstOrDefault()?.ErrorMessage ?? "Response has validation errors"
            };

            return response;
        }

        public static Response<T> ValidationError(List<string> validationMessages)
        {
            //var response = new Response<T> { ResultType = ResultType.ValidationError, Message = "Response has validation errors", ValidationMessages = validationMessages.ToImmutableList() };
            var response = new Response<T> { ResultType = ResultType.ValidationError, Message = "Response has validation errors" };

            return response;
        }

        public static Response<T> Warning(string warningMessage, T result)
        {
            var response = new Response<T>
            {
                ResultType = ResultType.Warning,
                Message = warningMessage,
                Result = result
            };

            return response;
        }

        public static Response<T> Failed(string errorMessage, ResultType responseCode = ResultType.Failed)
        {
            var response = new Response<T> { ResultType = ResultType.Error, Message = errorMessage };

            return response;
        }
        public static Response<T> Empty()
        {
            var response = new Response<T> { ResultType = ResultType.Empty };

            return response;
        }
    }

    public class Response
    {
        public Response()
        {
            this.ResultType = ResultType.Success;
        }

        public virtual bool HasResult
        {
            get
            {
                return false;
            }
        }

        public object Result { get; protected set; }

        public bool Successful
        {
            get
            {
                return this.ResultType == ResultType.Success || this.ResultType == ResultType.Warning;
            }
        }
        public ResultType ResultType { get; set; }
        public string Message { get; set; }
        public List<string> ValidationMessages { get; set; }

        public static Response Success()
        {
            var response = new Response
            {
                ResultType = ResultType.Success
            };
            return response;
        }

        public static Response Failed(string message)
        {
            var response = new Response { ResultType = ResultType.Error, Message = message };
            return response;
        }
        public static Response ValidationError(List<string> validationMessages)
        {
            var response = new Response { ResultType = ResultType.ValidationError, ValidationMessages = validationMessages };

            return response;
        }
        public static Response Warning(string warningMessage)
        {
            var response = new Response { ResultType = ResultType.Warning, Message = warningMessage };

            return response;
        }
        public static Response CustomerInformation(string customerInformationMessage)
        {
            var response = new Response
            {
                ResultType = ResultType.CustomerInformation,
                Message = customerInformationMessage
            };

            return response;
        }
        public static Response Empty()
        {
            var response = new Response { ResultType = ResultType.Empty };

            return response;
        }
        public class PagedList<T> where T : class
        {
            public PagedList()
            {
                Data = new List<T>();
            }

            public PagedList(List<T> data, int totalCount, int pageNumber, int pageSize)
            {
                Data = data ?? new List<T>();
                TotalCount = totalCount;
                PageNumber = pageNumber;
                PageSize = pageSize;
                TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);
            }

            public List<T> Data { get; set; }
            public int TotalCount { get; set; }
            public int PageSize { get; set; }
            public int PageNumber { get; set; }
            public int TotalPages { get; set; }
            public bool HasPreviousPage => PageNumber > 1;
            public bool HasNextPage => PageNumber < TotalPages;
        }

    }
}
