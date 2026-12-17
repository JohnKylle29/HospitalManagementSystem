// Load Partial View
function loadPatientsPartial() { return HmsWorkspace.refresh("#patientsTableContainer", "/Patients/Patients"); }

// Save Patient Function
function savePatient(button) {
    var form = document.getElementById("addPatientForm");

    if (!form.reportValidity()) return;  // Ensure form is valid

    var gender = $("#gender").val();
    var civilStatus = $("#civilStatus").val();

    if (!gender || !civilStatus) {
        if (!gender) HmsFeedback.field(form.querySelector('#gender'), 'Select a gender.', true);
        if (!civilStatus) HmsFeedback.field(form.querySelector('#civilStatus'), 'Select a civil status.', Boolean(gender));
        return;
    }

    var complains = [];
    $('#complainRowsContainer input[name="complains[]"]').each(function () {
        var value = $(this).val().trim();
        if (value) {
            complains.push(value);
        }
    });

    if (complains.length === 0) {
        HmsFeedback.field(form.querySelector('[name="complains[]"]'), 'Enter at least one complaint before saving.', true);
        return;
    }

    var patientData = {
        FirstName: formatName($("#firstName").val()),
        MiddleName: formatName($("#middleName").val()),
        LastName: formatName($("#lastName").val()),
        BirthDate: $("#dobirth").val(),
        Age: $("#age").val(),
        Gender: gender,
        CivilStatus: civilStatus,
        Address: $("#address").val(),
        Complains: complains.map(c => formatComplaint(c))
    };



    HmsFeedback.submit(button, {
        url: '/Patients/SavePatient',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(patientData),
        success: function (response) {
            const duplicateId = /^This patient already exists\. Patient ID: (\d+)$/.exec(response.message || '')?.[1];
            HmsFeedback.result(response, 'Patient registered and complaints saved.', duplicateId
                ? `This patient already has a record. Search for Patient ID ${duplicateId} in Patient List.`
                : 'The patient could not be registered. Review the details and try again.');
            if (response.success) {
                $("#addPatientModal").modal('hide');
                $("#addPatientForm")[0].reset();
                loadPatientsPartial();
            }
        },
        error: function (xhr, status, error) {

            HmsFeedback.notice('Registration could not be confirmed. Check Patient List before retrying.');
        }
    });
}

// Preview Patient (Display Patient Info for Edit)
function previewPatient(patientId) {
    $("[data-hms-patient]").text("Patient ID: " + patientId);
    $.ajax({
        url: '/Patients/GetPatientById',
        type: 'GET',
        data: { patientId: patientId },
        success: function (response) {
            $("#PfirstName").val(response.FirstName);
            $("#PmiddleName").val(response.MiddleName);
            $("#PlastName").val(response.LastName);

            if (response.BirthDate) {
                var timestamp = parseInt(response.BirthDate.match(/\d+/)[0]);
                var birthDate = new Date(timestamp);
                $("#Pdobirth").val(birthDate.toISOString().split('T')[0]);
                EditcalculateAge(document.getElementById('Pdobirth'), document.getElementById('Page'));
            } else {
                $("#Pdobirth").val('');
                $("#Page").val('');
            }

            $("#Pgender").val(response.Gender);
            $("#PcivilStatus").val(response.CivilStatus);
            $("#Paddress").val(response.Address);
            $("#PpatientId").val(response.PatientID);

            loadPatientsPartial();

            // Clear previous complaints list
            $("#existingComplainsList").empty();

            // Populate existing complaints
            if (response.Complains && response.Complains.length > 0) {
                response.Complains.forEach(function (complain) {
                    var listItem = `
                        <li class="list-group-item">
                            <div class="row">
                                <div class="col-8">${complain.ComplainText}</div>
                                <div class="col-4 text-muted text-end">${complain.DateComplain}</div>
                            </div>
                        </li>`;
                    $("#existingComplainsList").append(listItem);
                });
            } else {
                $("#existingComplainsList").append('<li class="list-group-item text-muted">No previous complaints.</li>');
            }

            // Clear any previous new complaint rows
            $("#editComplainRowsContainer").empty();

            // Add one editable field for new complaint
            addEditComplainRow("editComplainRowsContainer");
        },
        error: function (xhr) {

            HmsFeedback.notice('The patient record could not be loaded. Close this window and open the record again.');
        }
    });
}

function addEditComplainRow(containerId) {
    var row = `
        <div class="input-group mb-2 complain-row">
            <input type="text" class="form-control" name="editNewComplains[]" placeholder="Enter new complain" required />
            <button type="button" class="btn btn-danger removeComplainBtn">Remove</button>
        </div>`;
    $(`#${containerId}`).append(row);
}

// Add Complaint Row Dynamically
$(document).on('click', '#editAddComplainBtn', function () {
    addEditComplainRow('editComplainRowsContainer');
});

// Edit Patient (Update Patient Info)
function editPatient(patientId, button) {
    var newComplains = [];
    $('#editComplainRowsContainer input[name="editNewComplains[]"]').each(function () {
        var value = $(this).val().trim();
        if (value) {
            newComplains.push(value);
        }
    });

    var firstName = $("#PfirstName").val().trim();
    var lastName = $("#PlastName").val().trim();
    var birthDate = $("#Pdobirth").val().trim();
    var age = $("#Page").val().trim();
    var gender = $("#Pgender").val();
    var civilStatus = $("#PcivilStatus").val();
    var address = $("#Paddress").val().trim();

    const missing = [
        [firstName, 'PfirstName', 'Enter the patient’s first name.'],
        [lastName, 'PlastName', 'Enter the patient’s last name.'],
        [birthDate, 'Pdobirth', 'Enter the patient’s date of birth.'],
        [age || !birthDate, 'Pdobirth', 'Check the date of birth to calculate the age.'],
        [gender, 'Pgender', 'Select a gender.'],
        [civilStatus, 'PcivilStatus', 'Select a civil status.'],
        [address, 'Paddress', 'Enter the patient’s address.']
    ].filter(([value]) => !value);
    if (missing.length) {
        missing.forEach(([, id, message], index) => {
            HmsFeedback.field(document.getElementById(id), message, index === 0);
        });
        return;
    }

    var patient = {
        PatientID: patientId,
        FirstName: formatName(firstName),
        MiddleName: formatName($("#PmiddleName").val()),
        LastName: formatName(lastName),
        BirthDate: birthDate,
        Age: age,
        Gender: gender,
        CivilStatus: civilStatus,
        Address: address,
        NewComplains: newComplains.map(c => formatComplaint(c))
    };



    HmsFeedback.submit(button, {
        url: '/Patients/EditPatient',
        type: 'POST',
        data: JSON.stringify(patient),
        contentType: 'application/json',
        success: function (response) {
            HmsFeedback.result(response, 'Patient record updated.', 'The changes could not be saved. Review the details and try again.');
            if (response.success) {
                $('#editPatientModal').modal('hide');
                $("#patientForm")[0].reset();
                loadPatientsPartial();
            }
        },
        error: function (xhr) {

            HmsFeedback.notice('The update could not be confirmed. Reopen the record to check its current details.');
        }
    });
}

// Save OPD Function
function saveOPD(patientId, btn) {
    var opdData = {
        PatientId: patientId
    };

    HmsFeedback.submit(btn, {
        url: '/Patients/SaveOPD',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(opdData),
        success: function (response) {
            HmsFeedback.result(response, "Outpatient visit started.", "Unable to start the outpatient visit.");
            if (response.success) {
                loadPatientsPartial();  // Reload or update OPD records if needed
            }
        },
        error: function (xhr, status, error) {

            HmsFeedback.notice('The visit could not be confirmed. Check the Outpatients list before retrying.');
        }
    });
}

// Add a Complain row in the form
function addComplainRow(containerId) {
    var row = `
        <div class="input-group mb-2 complain-row">
            <input type="text" class="form-control" name="complains[]" placeholder="Enter complain" required />
            <button type="button" class="btn btn-danger removeComplainBtn">Remove</button>
        </div>`;
    $(`#${containerId}`).append(row);
}

// Remove a Complain row
$(document).on('click', '.removeComplainBtn', function () {
    $(this).closest('.complain-row').remove();
});

// Add default complain row when modal is opened
$(document).on('show.bs.modal', '#addPatientModal', function () {
    $('#complainRowsContainer').empty();
    addComplainRow('complainRowsContainer');
});

// Add a new complain row when +Add button is clicked
$(document).on('click', '#addComplainBtn', function () {
    addComplainRow('complainRowsContainer');
});

// Helper functions for formatting
function formatName(name) {
    return name.trim().toLowerCase().replace(/\b\w/g, function (match) {
        return match.toUpperCase();
    });
}

function formatComplaint(complaint) {
    complaint = complaint.trim().toLowerCase();
    if (complaint.length === 0) return "";
    return complaint.charAt(0).toUpperCase() + complaint.slice(1);
}

