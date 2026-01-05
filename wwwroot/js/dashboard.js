// Initialize SignalR Connection
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/notificationHub")
    .build();

connection.on("ReceiveNotification", function (message, count) {
    updateNotificationCount(count);
    fetchNotifications();
});

connection.start().catch(err => console.error(err.toString()));

$(document).ready(function () {
    fetchNotificationCount();
    fetchNotifications();

    // Handle Bell Click
    $("#dropdownMenuButton1").on("click", function () {
        markNotificationsAsRead();
    });
});

function fetchNotificationCount() {
    $.get("/Notification/GetLatest", function (data) {
        let unread = data.filter(n => !n.isRead).length;
        updateNotificationCount(unread);
    });
}

function updateNotificationCount(count) {
    const badge = $(".notification-badge");
    if (count > 0) {
        badge.text(count).removeClass("d-none");
    } else {
        badge.addClass("d-none");
    }
}

function fetchNotifications() {
    const portalId = parseInt($("#UserPortalId").val()) || 1; // Default to Owner if not found
    $.get("/Notification/GetLatest", function (data) {
        const list = $(".notification-dropdown .list-group");
        list.empty();

        if (data.length === 0) {
            list.append('<div class="p-3 text-center text-muted small">No notifications</div>');
            return;
        }

        data.forEach(n => {
            const activeClass = n.isRead ? "" : "unread-notification";
            let url = "#";
            let linkText = n.message;
            let subText = n.createdAt;

            if (portalId === 1) { // Owner
                url = `/Owner/MyApplications#app-${n.ndcApplicationId || ''}`;
            } else if (portalId === 2) { // Dealer
                // Link to details ONLY if still in dealer's court (Status 1)
                if (n.status === 1) {
                    url = `/Dealer/Details/${n.ndcApplicationId}`;
                } else {
                    // If processed, just go to the pending list (where it won't be, but it's the dealer's main area)
                    // Or keep it as # but show "Processed"
                    url = `/Dealer/MyApplications`;
                    linkText = `(Processed) ${n.message}`;
                }
            }

            list.append(`
                <a href="${url}" class="list-group-item list-group-item-action border-secondary ${activeClass}">
                    <div class="d-flex w-100 justify-content-between">
                        <p class="mb-1 small fw-medium">${linkText}</p>
                    </div>
                    <small class="text-muted">${subText}</small>
                </a>
            `);
        });
    });
}

function markNotificationsAsRead() {
    $.post("/Notification/MarkAsRead", function () {
        $(".notification-badge").addClass("d-none");
    });
}
