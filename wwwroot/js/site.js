// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


$('#addlabadminbutton').click(function (e) {

    e.preventDefault();

    $.ajax({
        url: '/Admin/Laboratories',
        type: 'POST',

        data: {
            name: $('#labName').val(),
            location: $('#labLocation').val(),
            labcode: $('#labCode').val(),
            labassistant: $('#labAssistant').val(),
            description: $('#labDescription').val(),
            status: $('#labStatus').val()
        },

        success: function (response) {
            console.log($('#labStatus').val());
            if (response.success) {
                alert(response.message);
                location.reload();
            }

        },

        error: function (xhr) {
            console.log($('#labStatus').val());
            alert('Something went wrong!');
            console.log(xhr.responseText);
        }
    });

});




$('#addEquipmentButton').click(function () {
    $('#equipmentForm')[0].reset();
    $('#EquipmentId').val('');
    $('#equipmentModalLabel').text('Add Equipment');
    $('#SaveEquipment').text('Save Equipment');
});

$('.edit-equipment').click(function () {
    const equipment = this.dataset;
    $('#EquipmentId').val(equipment.equipmentId);
    $('#EquipmentName').val(equipment.equipmentName);
    $('#Category').val(equipment.category);
    $('#Condition').val(equipment.condition);
    $('#Description').val(equipment.description);
    $('#Quantity').val(equipment.quantity);
    $('#Laboratory').val(equipment.laboratoryId || '');
    $('#equipmentModalLabel').text('Update Equipment');
    $('#SaveEquipment').text('Update Equipment');
    bootstrap.Modal.getOrCreateInstance(document.getElementById('equipmentModal')).show();
});

$('#SaveEquipment').click(function (e) {
    e.preventDefault();

    const equipmentId = $('#EquipmentId').val();

    $.ajax({
        url: equipmentId ? $('#equipmentForm').data('update-url') : $('#equipmentForm').data('create-url'),
        type: 'POST',
        data: {
            id: equipmentId,
            EquipmentName: $('#EquipmentName').val(),
            Category: $('#Category').val(),
            Quantity: $('#Quantity').val(),
            laboratoryId: $('#Laboratory').val() || null,
            labname: $('#Laboratory option:selected').data('name') || '',
            Condition: $('#Condition').val(),
            Description: $('#Description').val()
        },
        success: function (response) {
            alert(response.message);
            location.reload();
        },
        error: function () {
            alert('Equipment could not be saved.');
        }
    });
});

$('.delete-equipment').click(function () {
    const button = $(this);

    if (confirm(`Delete ${button.data('equipment-name')}? Its reservations, loans, and maintenance history will also be deleted.`)) {
        $.ajax({
            url: button.data('url'),
            type: 'POST',
            data: { id: button.data('equipment-id') },
            success: function (response) {
                alert(response.message);
                location.reload();
            },
            error: function (xhr) {
                alert(xhr.responseJSON?.message || 'Equipment could not be deleted.');
            }
        });
    }
});

$('#addCategoryButton').click(function () {
    $('#CategoryId').val('');
    $('#CategoryName').val('');
    $('#CategoryDescription').val('');
    $('#categoryModalLabel').text('Add Category');
    $('#SaveCategory').text('Save Category');
});

$('.edit-category').click(function () {
    const category = this.dataset;
    $('#CategoryId').val(category.categoryId);
    $('#CategoryName').val(category.categoryName);
    $('#CategoryDescription').val(category.categoryDescription);
    $('#categoryModalLabel').text('Update Category');
    $('#SaveCategory').text('Update Category');
    bootstrap.Modal.getOrCreateInstance(document.getElementById('categoryModal')).show();
});

$('#SaveCategory').click(function (e) {
    e.preventDefault();

    const categoryId = $('#CategoryId').val();

    $.ajax({
        url: categoryId ? $(this).data('update-url') : $(this).data('create-url'),
        type: 'POST',
        data: {
            id: categoryId,
            categoryName: $('#CategoryName').val(),
            categoryDescription: $('#CategoryDescription').val()
        },
        success: function (response) {
            alert(response.message);
            location.reload();
        },
        error: function () {
            alert('Category could not be saved.');
        }
    });
});

$('.delete-category').click(function () {
    const button = $(this);

    if (confirm(`Delete ${button.data('category-name')}?`)) {
        $.ajax({
            url: button.data('url'),
            type: 'POST',
            data: { id: button.data('category-id') },
            success: function (response) {
                alert(response.message);
                location.reload();
            },
            error: function () {
                alert('Category could not be deleted.');
            }
        });
    }
});