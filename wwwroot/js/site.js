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