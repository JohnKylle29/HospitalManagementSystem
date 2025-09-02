
$(document).ready(function () {
    $('#dataTable').DataTable({
        "responsive": true,
        "paging": true,
        "lengthMenu": [5, 10, 25, 50],
        "pageLength": 10,
        "ordering": true,
        "searching": true,
        "info": true,
        "language": {
            emptyTable: "No patients found",
            "paginate": {
                "previous": "<",
                "next": ">"
            }
        }
    });
});