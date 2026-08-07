const AdminBillingModule = (function () {
    let feeTypesList = [];
    let studentsList = [];

    async function init() {
        // Set default due date to 30 days from now
        const d = new Date();
        d.setDate(d.getDate() + 30);
        const dateInput = document.getElementById('input-assign-duedate');
        if (dateInput) {
            dateInput.value = d.toISOString().split('T')[0];
        }

        await loadFeeLedger();
        await loadFeeTypes();
        await loadStudents();
    }

    async function loadFeeLedger() {
        try {
            const data = await ApiService.get(ApiService.ROUTES.BILLING.LEDGER);
            const ledger = Array.isArray(data) ? data : (data && Array.isArray(data.data) ? data.data : []);
            const tbody = document.getElementById('billing-admin-tbody');

            if (!tbody) return;

            if (ledger.length === 0) {
                tbody.innerHTML = `<tr><td colspan="6" class="text-secondary" style="text-align: center;">No fee assignments present on ledger.</td></tr>`;
                
                // Reset card values to $0.00 if ledger is empty
                updateSummaryCards(0, 0);
                return;
            }

            // 🧮 STEP 1: Compute Live Totals Directly from the Current Dataset
            const totalOutstanding = ledger
                .filter(i => (i.status || i.Status) !== 'Paid')
                .reduce((sum, i) => sum + (i.amount || i.Amount || 0), 0);

            const totalPaid = ledger
                .filter(i => (i.status || i.Status) === 'Paid')
                .reduce((sum, i) => sum + (i.amount || i.Amount || 0), 0);

            // 📊 STEP 2: Update the Top Metric Card Values
            updateSummaryCards(totalOutstanding, totalPaid);

            // 🧱 STEP 3: Populate Table Rows
            tbody.innerHTML = ledger.map(i => {
                const statusValue = i.status || i.Status || 'Unpaid';
                const idValue = i.id || i.Id;
                const amtValue = i.amount || i.Amount || 0;
                const feeName = i.feeType?.name || i.FeeType?.Name || i.description || 'Fee';
                const sName = i.student?.fullName || i.Student?.FullName || 'Student';
                const sIndex = i.student?.indexNumber || i.Student?.IndexNumber || 'N/A';

                return `
                    <tr>
                        <td><strong>${sName}</strong> (${sIndex})</td>
                        <td>${feeName}</td>
                        <td style="font-weight: 700; color: var(--primary-navy);">$${amtValue.toFixed(2)}</td>
                        <td><span class="badge badge-${statusValue === 'Paid' ? 'approved' : 'held'}">${statusValue}</span></td>
                        <td>${statusValue === 'Paid' ? `Receipt #${i.receiptNumber || 'REC'}<br><small>${new Date(i.paidAt || Date.now()).toLocaleDateString()}</small>` : 'Unpaid'}</td>
                        <td>
                            ${statusValue === 'Unpaid' 
                                ? `<button class="btn btn-sm btn-danger" onclick="AdminBillingModule.cancelUnpaidFee(${idValue})">Cancel Assignment</button>` 
                                : '<span class="text-secondary" style="font-size: 12px;">Paid (Immutable [BRD Rule 9])</span>'}
                        </td>
                    </tr>
                `;
            }).join('');
        } catch (err) {
            console.error("Failed to load fee ledger:", err);
        }
    }

    // Helper function to update the top summary card HTML text nodes safely
    function updateSummaryCards(outstanding, paid) {
        const outstandingEl = document.getElementById('text-total-outstanding');
        if (outstandingEl) outstandingEl.textContent = `$${outstanding.toFixed(2)}`;

        const paidEl = document.getElementById('text-total-paid');
        if (paidEl) paidEl.textContent = `$${paid.toFixed(2)}`;
    }

    async function loadFeeTypes() {
        try {
            const data = await ApiService.get(ApiService.ROUTES.BILLING.FEE_TYPES);
            feeTypesList = Array.isArray(data) ? data : (data && Array.isArray(data.data) ? data.data : []);
            const tbody = document.getElementById('fee-types-tbody');

            if (!tbody) return;

            if (feeTypesList.length === 0) {
                tbody.innerHTML = `<tr><td colspan="3" class="text-secondary" style="text-align: center;">No fee types present.</td></tr>`;
                return;
            }

            tbody.innerHTML = feeTypesList.map(ft => `
                <tr>
                    <td><strong>${ft.name || ft.Name}</strong></td>
                    <td><span class="badge badge-${(ft.isActive || ft.IsActive) ? 'approved' : 'rejected'}">${(ft.isActive || ft.IsActive) ? 'Active' : 'Deactivated'}</span></td>
                    <td>
                        <button class="btn btn-sm btn-danger" onclick="AdminBillingModule.deleteFeeType(${ft.id || ft.Id})">Deactivate Fee Type</button>
                    </td>
                </tr>
            `).join('');
        } catch (err) {
            console.error("Failed to load fee types:", err);
        }
    }

    async function loadStudents() {
        try {
            const data = await ApiService.get(ApiService.ROUTES.STUDENTS.DIRECTORY);
            studentsList = Array.isArray(data) ? data : (data && Array.isArray(data.data) ? data.data : []);
        } catch (err) {
            console.error("Failed to load students directory:", err);
        }
    }

    function openAssignFeeModal() {
        const studentSelect = document.getElementById('select-assign-student');
        if (studentSelect) {
            studentSelect.innerHTML = `<option value="">-- Select Student --</option>` +
                studentsList.map(s => `<option value="${s.id || s.Id}">${s.fullName || s.FullName || 'Student'} (${s.indexNumber || s.IndexNumber || 'N/A'})</option>`).join('');
        }

        const feeTypeSelect = document.getElementById('select-assign-feetype');
        if (feeTypeSelect) {
            feeTypeSelect.innerHTML = `<option value="">-- Select Fee Type --</option>` +
                feeTypesList.map(ft => `<option value="${ft.id || ft.Id}">${ft.name || ft.Name || 'Fee Type'}</option>`).join('');
        }
        document.getElementById('modal-assign-fee')?.classList.add('active');
    }

    function closeAssignFeeModal() { 
        document.getElementById('modal-assign-fee')?.classList.remove('active'); 
    }

    async function submitAssignFee() {
        const studentId = parseInt(document.getElementById('select-assign-student').value);
        const feeTypeId = parseInt(document.getElementById('select-assign-feetype').value);
        const amt = parseFloat(document.getElementById('input-assign-amount').value);
        const dueDateValue = document.getElementById('input-assign-duedate').value; 
        
        let billingPeriod = "2026/Semester 2"; 
        if (dueDateValue) {
            const dateParts = dueDateValue.split('-'); 
            billingPeriod = `${dateParts[0]}/${dateParts[1]}`; 
        }

        const description = "System Fee Assignment (Admin Tool Allocation Invoice)";
        const chosenStudent = studentsList.find(s => (s.id || s.Id) === studentId);
        const facultyId = parseInt(chosenStudent?.facultyId || chosenStudent?.FacultyId || 1);

        if (isNaN(studentId) || isNaN(feeTypeId) || isNaN(amt) || amt <= 0) {
            ToastService.error("Please verify that all fields have been selected with valid inputs.");
            return;
        }

        try {
            await ApiService.post(ApiService.ROUTES.BILLING.ASSIGN_FEE, {
                feeTypeId: feeTypeId,
                amount: amt,
                billingPeriod: billingPeriod, 
                description: description,     
                studentId: studentId,
                facultyId: facultyId
            });

            ToastService.success("Fee assigned successfully! Transaction committed to ledger database.");
            closeAssignFeeModal();
            
            document.getElementById('input-assign-amount').value = '';
            await loadFeeLedger();
        } catch (err) {
            ToastService.error(err.message || "Failed to finalize ledger assignment record parameters.");
        }
    }

    function openCreateFeeTypeModal() { document.getElementById('modal-create-feetype')?.classList.add('active'); }
    function closeFeeTypeModal() { document.getElementById('modal-create-feetype')?.classList.remove('active'); }

    async function submitCreateFeeType() {
        const nameInput = document.getElementById('input-feetype-name');
        if (!nameInput) return;

        const name = nameInput.value.trim();
        if (!name) return;

        try {
            await ApiService.post(ApiService.ROUTES.BILLING.CREATE_FEE_TYPE, { Name: name });
            ToastService.success("Fee type created successfully.");
            nameInput.value = '';
            closeFeeTypeModal();
            await loadFeeTypes();
        } catch (err) {
            ToastService.error(err.message || "Failed to create fee type.");
        }
    }

    async function deleteFeeType(id) {
        try {
            await ApiService.delete(`${ApiService.ROUTES.BILLING.FEE_TYPES}/${id}`);
            ToastService.success("Fee type deactivated successfully.");
            await loadFeeTypes();
        } catch (err) {
            ToastService.error(err.message || "Failed to deactivate fee type.");
        }
    }

    async function cancelUnpaidFee(id) {
        try {
            await ApiService.delete(`${ApiService.ROUTES.BILLING.LEDGER}/${id}`);
            ToastService.success("Fee assignment cancelled successfully.");
            await loadFeeLedger();
        } catch (err) {
            ToastService.error(err.message || "Failed to cancel fee assignment.");
        }
    }

    return {
        init,
        openAssignFeeModal,
        closeAssignFeeModal,
        submitAssignFee,
        openCreateFeeTypeModal,
        closeFeeTypeModal,
        submitCreateFeeType,
        deleteFeeType,cancelUnpaidFee};})();
        
        document.addEventListener('DOMContentLoaded', AdminBillingModule.init);