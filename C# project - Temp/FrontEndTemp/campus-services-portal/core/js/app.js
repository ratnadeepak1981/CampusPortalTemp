// js/app.js

// 1. Core function to load layout fragments dynamically
async function loadCommonLayout() {
    try {
        // Adjust path back to root depending on where the current page lives
        const pathToRoot = window.location.pathname.includes('/modules/') ? '../../' : './';

        // Load Header
        const headerEl = document.querySelector('header');
        if (headerEl) {
            const res = await fetch(`${pathToRoot}shared/header.html`);
            headerEl.innerHTML = await res.text();
        }

        // Load Sidebar
        const sidebarEl = document.querySelector('aside');
        if (sidebarEl) {
            const res = await fetch(`${pathToRoot}shared/sidebar.html`);
            sidebarEl.innerHTML = await res.text();
            highlightActiveLink();
        }

        // Load Footer
        const footerEl = document.querySelector('footer');
        if (footerEl) {
            const res = await fetch(`${pathToRoot}shared/footer.html`);
            footerEl.innerHTML = await res.text();
        }
    } catch (err) {
        console.error("Failed to inject semantic layout elements:", err);
    }
}

// 2. Automatically highlight the active sidebar item based on current page url
function highlightActiveLink() {
    const currentPath = window.location.pathname;
    const links = document.querySelectorAll('.sidebar-link');
    links.forEach(link => {
        if (currentPath.includes(link.getAttribute('href').replace('../', ''))) {
            link.classList.add('active');
        }
    });
}

// 3. Centralized logout handler available globally
window.handleLogout = function() {
    localStorage.clear();
    const pathToRoot = window.location.pathname.includes('/modules/') ? '../../' : './';
    window.location.href = `${pathToRoot}modules/auth/login.html`;
};

// Initialize layout elements as soon as DOM loads
document.addEventListener('DOMContentLoaded', loadCommonLayout);
