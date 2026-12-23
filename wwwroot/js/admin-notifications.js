(() => {
    const root = document.getElementById("adminNotifications");
    if (!root || !window.signalR) return;

    const list = document.getElementById("adminNotificationList");
    const count = document.getElementById("adminNotificationCount");
    const markReadButton = document.getElementById("markNotificationsRead");
    const storageKey = "labledger.admin.registrationNotifications";
    let notifications = [];

    try {
        notifications = JSON.parse(localStorage.getItem(storageKey) || "[]");
        if (!Array.isArray(notifications)) notifications = [];
    } catch {
        notifications = [];
    }

    const save = () => localStorage.setItem(storageKey, JSON.stringify(notifications));

    const render = () => {
        const unreadCount = notifications.filter(notification => !notification.read).length;
        count.textContent = unreadCount > 99 ? "99+" : unreadCount;
        count.classList.toggle("d-none", unreadCount === 0);
        document.getElementById("adminNotificationBell")
            .setAttribute("aria-label", `Notifications, ${unreadCount} unread`);

        list.replaceChildren();
        if (notifications.length === 0) {
            const emptyMessage = document.createElement("p");
            emptyMessage.className = "admin-notification-empty";
            emptyMessage.textContent = "No new user registrations.";
            list.append(emptyMessage);
            return;
        }

        for (const notification of notifications) {
            const link = document.createElement("a");
            link.className = `admin-notification-item${notification.read ? " is-read" : " is-unread"}`;
            link.href = root.dataset.usersUrl;

            const title = document.createElement("strong");
            title.textContent = `${notification.name || "A new user"} registered`;
            const date = document.createElement("small");
            date.textContent = new Date(notification.registeredAtUtc).toLocaleString();
            link.append(title, date);
            link.addEventListener("click", () => {
                notification.read = true;
                save();
            });
            list.append(link);
        }
    };

    markReadButton.addEventListener("click", () => {
        notifications = notifications.map(notification => ({ ...notification, read: true }));
        save();
        render();
    });

    render();

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(root.dataset.hubUrl)
        .withAutomaticReconnect()
        .build();

    connection.on("NewUserRegistered", registration => {
        notifications.unshift({
            id: crypto.randomUUID(),
            name: registration.name,
            registeredAtUtc: registration.registeredAtUtc,
            read: false
        });
        notifications = notifications.slice(0, 30);
        save();
        render();
    });

    const startConnection = async () => {
        try {
            await connection.start();
        } catch (error) {
            console.error("Admin notification connection failed:", error);
            window.setTimeout(startConnection, 5000);
        }
    };

    startConnection();
})();