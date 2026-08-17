using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace CitasMedicas.Web.Modules.Appointments.BookAppointment;

public class BookAppointmentController(BookAppointmentService bookAppointmentService) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookAppointmentRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            StoreInvalidRequest(request);
            return RedirectToAvailability(request);
        }

        var response = await bookAppointmentService.BookAsync(request, cancellationToken);
        if (response.Result == BookAppointmentResult.DoctorNotFound)
        {
            return NotFound();
        }

        if (response.Result == BookAppointmentResult.Booked && response.Confirmation is not null)
        {
            var confirmation = response.Confirmation;
            var date = confirmation.Date.ToString("dddd, d 'de' MMMM 'de' yyyy", new CultureInfo("es-CO"));
            TempData["BookingSuccess"] = $"Reserva confirmada con {confirmation.DoctorFullName} para el {date} de {confirmation.StartTime:HH\\:mm} a {confirmation.EndTime:HH\\:mm}.";
        }
        else
        {
            StoreSubmittedValues(request);
            (TempData["BookingError"], TempData["BookingErrorField"]) = response.Result switch
            {
                BookAppointmentResult.InvalidPatientName => ("Corrige el nombre del paciente para continuar.", "PatientName"),
                BookAppointmentResult.InvalidDate => ("Solo se pueden reservar citas de lunes a viernes.", "Date"),
                BookAppointmentResult.ScheduleAlreadyBooked => ("El horario seleccionado acaba de ser reservado por otra persona. Elige otro horario.", "DoctorAvailabilityId"),
                _ => ("El horario seleccionado ya no está disponible. Elige otro horario.", "DoctorAvailabilityId")
            };
        }

        return RedirectToAvailability(request);
    }

    private RedirectToActionResult RedirectToAvailability(BookAppointmentRequest request) =>
        RedirectToAction("Index", "ViewDoctorAvailability", new { doctorId = request.DoctorId, date = request.Date });

    private void StoreInvalidRequest(BookAppointmentRequest request)
    {
        var field = ModelState.ContainsKey(nameof(request.PatientName))
            ? nameof(request.PatientName)
            : nameof(request.DoctorAvailabilityId);
        var message = ModelState[field]?.Errors.FirstOrDefault()?.ErrorMessage;

        TempData["BookingError"] = string.IsNullOrWhiteSpace(message)
            ? "Completa los datos de la reserva correctamente."
            : message;
        TempData["BookingErrorField"] = field;

        StoreSubmittedValues(request, preservePatientName: field != nameof(request.PatientName));
    }

    private void StoreSubmittedValues(BookAppointmentRequest request, bool preservePatientName = true)
    {
        if (preservePatientName && !string.IsNullOrWhiteSpace(request.PatientName))
        {
            TempData["BookingPatientName"] = request.PatientName.Trim();
        }

        if (request.DoctorAvailabilityId > 0)
        {
            TempData["BookingScheduleId"] = request.DoctorAvailabilityId;
        }
    }
}
