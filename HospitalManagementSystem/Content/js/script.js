$(document).ready(function () {
    $('#dataTable').DataTable({
        "paging": true,       // Ensure pagination is enabled
        "searching": true,    // Ensure search box is enabled
        "ordering": true,     // Ensure column sorting is enabled
        "info": true,         // Ensure "Showing X to Y of Z entries" is shown
        "lengthChange": true, // Allow changing number of rows displayed
        "autoWidth": false    // Prevent layout issues
    });
});

$(function () {
    "use strict";

    const tooltipTriggerList = document.querySelectorAll('[data-bs-toggle="tooltip"]')
    const tooltipList = [...tooltipTriggerList].map(tooltipTriggerEl => new bootstrap.Tooltip(tooltipTriggerEl))

    $(".mobile-search-icon").on("click", function () {
        $(".search-bar").addClass("full-search-bar")
    }),

        $(".search-close").on("click", function () {
            $(".search-bar").removeClass("full-search-bar")
        }),

        $(".mobile-toggle-menu").on("click", function () {
            $(".wrapper").addClass("toggled")
        }),

        $(".toggle-icon").click(function () {
            $(".wrapper").hasClass("toggled") ? ($(".wrapper").removeClass("toggled"),
                $(".wrapper").removeClass("toggled")) : ($(".wrapper").addClass("toggled"))
        }),

        $(".logo-icon").click(function () {
            $(".wrapper").hasClass("toggled") ? ($(".wrapper").removeClass("toggled"),
                $(".wrapper").removeClass("toggled")) : ($(".wrapper").addClass("toggled"))
        })


    //$("wrapper").toggleClass("toggled");

    //if ($("body").hasClass("sidebar-is-expanded")) {
    //$('[data-toggle="tooltip"]').tooltip("destroy");
    //} else {
    //$('[data-toggle="tooltip"]').tooltip(global.tooltipOptions);
    //}

    //{"background-color": "yellow", "font-size": "200%"}



    $(".dark-mode").on("click", function () {
        if ($(".dark-mode-icon i").attr("class") == 'bx bx-sun') {
            $(".dark-mode-icon i").attr("class", "bx bx-moon");
            $("html").attr("class", "light-theme")
        } else {
            $(".dark-mode-icon i").attr("class", "bx bx-sun");
            $("html").attr("class", "dark-theme")
        }

    });




    $(function () {
        $("#menu").metisMenu()
    })

    $(function () {
        for (var e = window.location, o = $(".metismenu li a").filter(function () {
            return this.href == e
        }).addClass("").parent().addClass("mm-active"); o.is("li");) o = o.parent("").addClass("mm-show").parent("").addClass("mm-active")
    }),


        $(document).ready(function () {
            $(window).on("scroll", function () {
                $(this).scrollTop() > 100 ? $(".back-to-top").fadeIn() : $(".back-to-top").fadeOut()
            }), $(".back-to-top").on("click", function () {
                return $("html, body").animate({
                    scrollTop: 0
                }, 600), !1
            })
        }),


        // switcher

        $("#LightTheme").on("click", function () {
            $("html").attr("data-bs-theme", "light")
        }),

        $("#DarkTheme").on("click", function () {
            $("html").attr("data-bs-theme", "dark")
        }),


        $(".dark-mode").click(function () {
            $("html").attr("data-bs-theme", function (i, v) {
                return v === 'dark' ? 'light1' : 'dark';
            })
        })


});
