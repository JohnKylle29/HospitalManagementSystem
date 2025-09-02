// Load Partial View
function loadPatientsPartial() {
    $.ajax({
        url: '/Patients/Patients',
        type: 'GET',
        success: function (data) {
            $("#patientsTableContainer").html(data);
            disableOPDButtons();  // Disable OPD buttons after loading
        },
        error: function () {
            alert("Error loading patient records.");
        }
    });
}

// Save Patient Function
function savePatient() {
    var form = document.getElementById("addPatientForm");

    if (!form.reportValidity()) return;  // Ensure form is valid

    var gender = $("#gender").val();
    var civilStatus = $("#civilStatus").val();

    if (!gender || !civilStatus) {
        alert("Please select a valid Gender and Civil Status.");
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
        alert("Please add at least one complain.");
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

    $("#savePatientBtn").prop("disabled", true); // Disable button to prevent duplicate submissions

    $.ajax({
        url: '/Patients/SavePatient',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(patientData),
        success: function (response) {
            alert(response.message);
            if (response.success) {
                $("#addPatientModal").modal('hide');
                $("#addPatientForm")[0].reset();
                loadPatientsPartial();
            }
        },
        error: function (xhr, status, error) {
            console.error("Save Error:", xhr.responseText);
            alert("An error occurred while saving the patient.");
        },
        complete: function () {
            $("#savePatientBtn").prop("disabled", false); // Re-enable button
        }
    });
}

// Preview Patient (Display Patient Info for Edit)
function previewPatient(patientId) {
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
            console.error("Preview Error:", xhr.responseText);
            alert("An error occurred while fetching patient data.");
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
function editPatient(patientId) {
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

    if (!firstName || !lastName || !birthDate || !age || !gender || !civilStatus || !address) {
        let missingFields = [];

        if (!firstName) missingFields.push("First Name");
        if (!lastName) missingFields.push("Last Name");
        if (!birthDate) missingFields.push("Birth Date");
        if (!age) missingFields.push("Age");
        if (!gender) missingFields.push("Gender");
        if (!civilStatus) missingFields.push("Civil Status");
        if (!address) missingFields.push("Address");

        alert("Please fill in the following field(s):\n\n" + missingFields.join("\n"));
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

    $("#editPatientBtn").prop("disabled", true); // Prevent duplicate requests

    $.ajax({
        url: '/Patients/EditPatient',
        type: 'POST',
        data: JSON.stringify(patient),
        contentType: 'application/json',
        success: function (response) {
            alert(response.message);
            if (response.success) {
                $('#editPatientModal').modal('hide');
                $("#patientForm")[0].reset();
                loadPatientsPartial();
            }
        },
        error: function (xhr) {
            console.error("Edit Error:", xhr.responseText);
            alert("An error occurred while editing the patient.");
        },
        complete: function () {
            $("#editPatientBtn").prop("disabled", false);
        }
    });
}

// Save OPD Function
function saveOPD(patientId, btn) {
    var opdData = {
        PatientId: patientId
    };

    $.ajax({
        url: '/Patients/SaveOPD',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(opdData),
        success: function (response) {
            alert(response.message);
            if (response.success) {
                loadPatientsPartial();  // Reload or update OPD records if needed
            }
        },
        error: function (xhr, status, error) {
            console.error("Save OPD Error:", xhr.responseText);
            alert("An error occurred while saving the OPD data.");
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
$('#addPatientModal').on('show.bs.modal', function () {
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

