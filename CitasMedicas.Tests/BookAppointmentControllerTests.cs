using CitasMedicas.Web.Modules.Appointments.BookAppointment;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CitasMedicas.Tests;

public class BookAppointmentControllerTests
{
    [Fact]
    public async Task Create_WithInvalidPatientName_ShowsFieldErrorWithoutPreservingName()
    {
        var controller = CreateController();
        controller.ModelState.AddModelError("PatientName", "El nombre del paciente es obligatorio.");

        var result = await controller.Create(Request(""), CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("El nombre del paciente es obligatorio.", controller.TempData["BookingError"]);
        Assert.Equal("PatientName", controller.TempData["BookingErrorField"]);
        Assert.Null(controller.TempData["BookingPatientName"]);
        Assert.Equal(3, controller.TempData["BookingScheduleId"]);
    }

    private static BookAppointmentController CreateController() => new(null!)
    {
        TempData = new TempDataDictionary(new DefaultHttpContext(), new TestTempDataProvider())
    };

    private static BookAppointmentRequest Request(string patientName) => new()
    {
        DoctorId = 7,
        DoctorAvailabilityId = 3,
        PatientName = patientName,
        Date = new DateOnly(2026, 8, 3)
    };

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
