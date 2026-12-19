(function () {
    if (!window.signalR) {
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/bookings")
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("BookingUpdated", function (update) {
        if (!update || !update.bookingId) {
            return;
        }

        const status = update.status || "Updated";
        const message = `Booking #${update.bookingId}: ${status}`;

        const alert = document.createElement("div");
        alert.className = "alert alert-info alert-dismissible fade show position-fixed top-0 start-50 translate-middle-x mt-3 shadow";
        alert.style.zIndex = "1080";
        alert.innerHTML = `<span>${message}</span><button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>`;
        document.body.appendChild(alert);

        window.setTimeout(() => alert.remove(), 8000);

        if (window.location.pathname.includes("/Bookings")) {
            window.setTimeout(() => window.location.reload(), 1200);
        }
    });

    connection.onreconnecting(() => {
        console.info("Booking updates are reconnecting.");
    });

    connection.onclose(() => {
        console.info("Booking update connection closed.");
    });

    connection.start().catch(function (error) {
        console.warn("Booking update connection could not start.", error);
    });
})();
