namespace TicketBooking.Bootstrap.Services;

public class ServiceResult
{
    public int Status { get; set; }
    public object? Body { get; set; }

    public static ServiceResult Ok(object body) => new() { Status = 200, Body = body };
    public static ServiceResult Created(object body) => new() { Status = 201, Body = body };
    public static ServiceResult Fail(int status, string error) => new() { Status = status, Body = new { error } };
}