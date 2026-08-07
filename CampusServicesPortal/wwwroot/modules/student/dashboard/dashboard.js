const StudentDashboardModule = (function () {
    let currentStudentId = 0;

    async function init() {
        const profile = AuthService.getUserProfile();
        if (!profile) return;
        currentStudentId = profile.id;

        await loadProfile();
        await loadDashboardMetrics();
    }

    async function loadProfile() {
        try {
            const data = await ApiService.get(ApiService.ROUTES.STUDENTS.GET_PROFILE(currentStudentId));
            const student = data.data || data;

            const studentName = student.name || student.Name || student.fullName || student.FullName || (AuthService.getUserProfile()?.fullName) || '';
            document.getElementById('student-index-badge').textContent = `Index: ${student.indexNumber || student.IndexNumber || 'N/A'}`;
            document.getElementById('profile-name').value = studentName;
            document.getElementById('profile-index').value = student.indexNumber || student.IndexNumber || '';
            document.getElementById('profile-faculty').value = student.facultyName || student.FacultyName || student.faculty?.name || student.Faculty?.Name || 'Faculty of Applied Sciences';
            document.getElementById('profile-contact').value = student.contactDetails || student.ContactDetails || '';
        } catch (err) {
            console.error("Failed to load student profile:", err);
        }
    }

    async function saveProfile() {
        try {
            const contact = document.getElementById('profile-contact').value;
            const name = document.getElementById('profile-name').value;
            await ApiService.put(ApiService.ROUTES.STUDENTS.UPDATE_PROFILE(currentStudentId), {
                fullName: name,
                contactDetails: contact
            });
            ToastService.success("Profile contact details updated successfully.");
        } catch (err) {
            ToastService.error(err.message || "Failed to update profile.");
        }
    }

    async function loadDashboardMetrics() {
        try {
            // ----------------------------------------------------
            // 🏡 1. Hostel Status Processing
            // ----------------------------------------------------
            const hostelRes = await ApiService.get(ApiService.ROUTES.HOSTEL.STUDENT_APPS).catch(() => null);
            const hostelApps = hostelRes?.data || hostelRes || [];
            const latestHostel = Array.isArray(hostelApps) && hostelApps.length > 0 ? hostelApps[0] : null;
            
            const hostelEl = document.getElementById('metric-hostel-status');
            if (hostelEl) {
                if (latestHostel) {
                    const statusStr = latestHostel.status || '';
                    hostelEl.textContent = statusStr === 'RoomAssigned' 
                        ? `Assigned (${latestHostel.assignedRoom?.roomNumber || 'Room'})`
                        : statusStr;
                } else {
                    hostelEl.textContent = "No Application";
                }
            }

            // ----------------------------------------------------
            // 💻 2. Lab Bookings Processing
            // ----------------------------------------------------
            const labRes = await ApiService.get(ApiService.ROUTES.LABS.STUDENT_BOOKINGS(currentStudentId)).catch(() => null);
            const labBookings = labRes?.data || labRes || [];
            const labEl = document.getElementById('metric-lab-bookings');
            if (labEl) {
                labEl.textContent = `${Array.isArray(labBookings) ? labBookings.length : 0} Active`;
            }

            // ----------------------------------------------------
            // 📊 3. Billing Balance Aggregation
            // ----------------------------------------------------
            const ledgerRes = await ApiService.get(ApiService.ROUTES.BILLING.LEDGER).catch(() => null);
            const ledger = ledgerRes?.data || ledgerRes || [];
            let unpaidTotal = 0;
            
            if (Array.isArray(ledger)) {
                unpaidTotal = ledger
                    .filter(item => {
                        const status = String(item.status || item.Status || '').toUpperCase().trim();
                        return status === 'OUTSTANDING' || status === 'UNPAID';
                    })
                    .reduce((sum, item) => sum + (item.amount || item.Amount || 0), 0);
            }
            
            const feeEl = document.getElementById('metric-fee-balance');
            if (feeEl) {
                feeEl.textContent = `$${unpaidTotal.toFixed(2)}`;
            }

            // ----------------------------------------------------
            // 📅 4. Upcoming Events Counter (FIXED FOR BACKEND ENVELOPE & STATUS)
            // ----------------------------------------------------
            const eventsRoute = ApiService.ROUTES.EVENTS?.MY_REGISTRATIONS || '/api/events/my-registrations';
            const eventsRes = await ApiService.get(eventsRoute).catch(() => null);
            
            // Extract response handling potential wrapper envelopes safely
            let eventsList = [];
            if (eventsRes) {
                if (Array.isArray(eventsRes)) {
                    eventsList = eventsRes;
                } else if (eventsRes.data && Array.isArray(eventsRes.data)) {
                    eventsList = eventsRes.data;
                } else if (eventsRes.Data && Array.isArray(eventsRes.Data)) {
                    eventsList = eventsRes.Data;
                }
            }
            
            const eventsEl = document.getElementById('metric-upcoming-events');
            if (eventsEl) {
                if (Array.isArray(eventsList)) {
                    // 🚀 THE CRITICAL LOOKUP FIX: Includes EVENTREGISTRATIONHELD in the status match matrix
                    const activeEventsCount = eventsList.filter(e => {
                        const status = String(e.status || e.Status || '').toUpperCase().trim();
                        return status.includes('CONFIRMED') || 
                               status.includes('APPROVED') || 
                               status.includes('HELD') || 
                               status === 'EVENTREGISTRATIONHELD';
                    }).length;
                    
                    eventsEl.textContent = `${activeEventsCount} Registered`;
                } else {
                    eventsEl.textContent = "0 Registered";
                }
            }

            // ----------------------------------------------------
            // 🔔 5. Notifications Feed
            // ----------------------------------------------------
            const notifRes = await ApiService.get(ApiService.ROUTES.NOTIFICATIONS.STUDENT_FEED(currentStudentId)).catch(() => null);
            const notifs = notifRes?.data || notifRes || [];
            const activityListEl = document.getElementById('recent-activity-list');
            
            if (activityListEl) {
                if (Array.isArray(notifs) && notifs.length > 0) {
                    activityListEl.innerHTML = notifs.slice(0, 4).map(n => `
                        <div style="padding: 10px 0; border-bottom: 1px solid var(--border-light); font-size: 13px;">
                            <div style="font-weight: 600; color: var(--primary-navy);">${n.type || 'Notice'}</div>
                            <div style="color: var(--text-primary); margin-top: 2px;">${n.message || n.Message}</div>
                        </div>
                    `).join('');
                } else {
                    activityListEl.innerHTML = `<p class="text-secondary" style="font-size: 13px;">No recent activity notifications.</p>`;
                }
            }

        } catch (err) {
            console.error("Failed to execute live dashboard metrics aggregation:", err);
        }
    }


    return {
        init,
        saveProfile
    };
})();

document.addEventListener('DOMContentLoaded', StudentDashboardModule.init);
