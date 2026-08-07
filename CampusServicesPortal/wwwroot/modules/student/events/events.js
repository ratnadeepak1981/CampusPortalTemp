const StudentEventsModule = (function () {
    let currentStudentId = 0;
    let eventsList = [];
    let myRegistrationsList = [];

    async function init() {
        const profile = AuthService.getUserProfile();
        if (!profile) return;
        currentStudentId = profile.id;

        await loadEventsData();
    }

    async function loadEventsData() {
        try {
            // 📡 Single Secure Fetch: Load global university master campus events list directory
            const data = await ApiService.get(ApiService.ROUTES.EVENTS.LIST);
            eventsList = data.data || data || [];
            
            const gridEl = document.getElementById('events-grid');
            if (!gridEl) return;

            if (eventsList.length === 0) {
                gridEl.innerHTML = `<p class="text-secondary" style="grid-column: 1/-1; text-align: center; padding: 40px;">No upcoming university events currently scheduled.</p>`;
                return;
            }

            gridEl.innerHTML = eventsList.map(e => {
                const eventId = e.id || e.Id;
                const maxCap = parseInt(e.capacity || e.Capacity || 0);
                const currentCount = parseInt(e.currentAttendeesCount || e.CurrentAttendeesCount || e.seatsTaken || 0);

                // 🛑 NEW INTUITIVE CHECK: Look inside the nested registrations list sent with the event object
                const eventRegistrations = e.registrations || e.Registrations || e.attendees || e.Attendees || [];
                
                const isAlreadyRegistered = Array.isArray(eventRegistrations) && eventRegistrations.some(r => {
                    // Match if the sub-list contains the student's ID or an object referencing it
                    const studentIdMatch = r.studentId || r.StudentId || r.id || r.Id || r;
                    return parseInt(studentIdMatch) === parseInt(currentStudentId);
                });

                const isFull = currentCount >= maxCap && maxCap > 0;
                let buttonHtml = '';

                // 🧱 EVALUATION MATRIX: Configure action buttons cleanly based on state
                if (isAlreadyRegistered) {
                    // Turn button gray and lock duplicate submissions
                    buttonHtml = `<button class="btn btn-secondary" disabled>✓ Registered</button>`;
                } else if (isFull) {
                    buttonHtml = `<button class="btn btn-danger" disabled>🚫 Fully Booked</button>`;
                } else {
                    buttonHtml = `<button class="btn btn-primary" onclick="StudentEventsModule.registerEvent(${eventId})">Register for Event</button>`;
                }

                const venueDisplay = e.venue?.name || e.Venue?.Name || e.venueName || e.VenueName || 'Main Campus';
                const startStr = e.startDateTime || e.StartDateTime;
                const endStr = e.endDateTime || e.EndDateTime;

                return `
                    <div class="card">
                        <div>
                            <div class="card-meta-row">
                                <span class="badge-approved">📍 ${venueDisplay}</span>
                                <span class="text-secondary">Seats: ${currentCount}/${maxCap}</span>
                            </div>
                            <h3>${e.title || e.Title}</h3>
                            <p class="text-secondary">${e.description || e.Description || 'No description provided.'}</p>
                            <div class="time-row">
                                <span>🗓️ <strong>Start:</strong></span>
                                <span>${new Date(startStr).toLocaleString([], {dateStyle: 'short', timeStyle: 'short'})}</span>
                            </div>
                            <div class="time-row">
                                <span>🏁 <strong>End:</strong></span>
                                <span>${new Date(endStr).toLocaleString([], {dateStyle: 'short', timeStyle: 'short'})}</span>
                            </div>
                        </div>
                        <div>
                            ${buttonHtml}
                        </div>
                    </div>
                `;
            }).join('');
        } catch (err) {
            console.error("Failed to render student events layout matrix:", err);
        }
    }


    async function registerEvent(eventId) {
        const selectedEvent = eventsList.find(e => (e.id || e.Id) === eventId);
        if (!selectedEvent) return;

        const maxCap = parseInt(selectedEvent.capacity || selectedEvent.Capacity || 0);
        const currentCount = parseInt(selectedEvent.currentAttendeesCount || selectedEvent.CurrentAttendeesCount || selectedEvent.seatsTaken || 0);

        // 🛡️ FRONTEND FIREWALL: Prevent call if seats packed before click action runs
        if (currentCount >= maxCap && maxCap > 0) {
            ToastService.error("Registration Conflict: This event has reached maximum seating capacity limits!");
            await loadEventsData();
            return;
        }

        try {
            await ApiService.post(ApiService.ROUTES.EVENTS.REGISTER, {
                eventId: eventId,
                studentId: currentStudentId
            });
            
            ToastService.success("Successfully registered for event! Your seat is secured.");
            await loadEventsData(); // Instantly re-renders list, turning the clicked button into gray '✓ Registered'
        } catch (err) {
            ToastService.error(err.message || "Failed to register for event.");
        }
    }

    return {
        init,
        registerEvent
    };
})();

document.addEventListener('DOMContentLoaded', StudentEventsModule.init);
