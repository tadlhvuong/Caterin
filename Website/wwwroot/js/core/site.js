
'use strict';

document.addEventListener('DOMContentLoaded', () => {

    // =====================================================
    // SHARED BODY SCROLL LOCK
    // =====================================================

    let isMobileMenuOpen = false;
    let isMobileSearchOpen = false;

    function syncBodyScrollLock() {
        document.body.classList.toggle(
            'overflow-hidden',
            isMobileMenuOpen || isMobileSearchOpen
        );
    }


    // =====================================================
    // MOBILE MENU
    // =====================================================

    function initMobileMenu() {
        const menu = document.querySelector('.mobile-menu');
        const overlay = document.querySelector('.mobile-menu-overlay');

        const openButton = document.querySelector(
            '.mobile-menu-toggle[aria-controls="mobileMenu"]'
        );

        const closeButton = menu?.querySelector('.close-button');

        if (!menu || !overlay || !openButton) return;

        function openMenu() {
            menu.classList.add('active');
            overlay.classList.add('active');

            menu.setAttribute('aria-hidden', 'false');
            overlay.setAttribute('aria-hidden', 'false');
            openButton.setAttribute('aria-expanded', 'true');

            isMobileMenuOpen = true;
            syncBodyScrollLock();
        }

        function closeMenu() {
            menu.classList.remove('active');
            overlay.classList.remove('active');

            menu.setAttribute('aria-hidden', 'true');
            overlay.setAttribute('aria-hidden', 'true');
            openButton.setAttribute('aria-expanded', 'false');

            isMobileMenuOpen = false;
            syncBodyScrollLock();
        }

        openButton.setAttribute('aria-expanded', 'false');

        openButton.addEventListener('click', openMenu);
        closeButton?.addEventListener('click', closeMenu);
        overlay.addEventListener('click', closeMenu);

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && isMobileMenuOpen) {
                closeMenu();
            }
        });

        // ---------------------------------------------
        // MOBILE MENU SUBMENUS
        // ---------------------------------------------

        menu.querySelectorAll(
            '[aria-controls]:not([aria-controls="mobileMenu"])'
        ).forEach(toggle => {

            const submenuId = toggle.getAttribute('aria-controls');
            const submenu = document.getElementById(submenuId);

            if (!submenu) return;

            const icon = toggle.querySelector('i');

            toggle.addEventListener('click', () => {
                const isExpanded =
                    toggle.getAttribute('aria-expanded') === 'true';

                toggle.setAttribute(
                    'aria-expanded',
                    String(!isExpanded)
                );

                submenu.classList.toggle('show', !isExpanded);
                icon?.classList.toggle('rotate-180', !isExpanded);
            });
        });
    }


    // =====================================================
    // MOBILE BOTTOM TABBAR
    // =====================================================

    function initMobileTabbar() {
        const mobileHeader = document.getElementById('mobileHeader');
        const mobileTabbar = document.querySelector('.mobile-bottom-tabbar');

        if (!mobileHeader || !mobileTabbar) return;

        function setTabbarVisible(visible) {
            mobileTabbar.classList.toggle('translate-y-0', visible);
            mobileTabbar.classList.toggle('opacity-100', visible);
            mobileTabbar.classList.toggle('pointer-events-auto', visible);

            mobileTabbar.classList.toggle('translate-y-full', !visible);
            mobileTabbar.classList.toggle('opacity-0', !visible);
            mobileTabbar.classList.toggle('pointer-events-none', !visible);

            document.body.classList.toggle('mobile-tabbar-visible', visible);
        }

        // Trạng thái ban đầu luôn ẩn.
        setTabbarVisible(false);

        if ('IntersectionObserver' in window) {
            const observer = new IntersectionObserver(([entry]) => {
                setTabbarVisible(!entry.isIntersecting);
            }, {
                threshold: 0
            });

            observer.observe(mobileHeader);
        } else {
            // Fallback cho trình duyệt không hỗ trợ IntersectionObserver.
            const updateTabbar = () => {
                setTabbarVisible(
                    mobileHeader.getBoundingClientRect().bottom <= 0
                );
            };

            window.addEventListener('scroll', updateTabbar, {
                passive: true
            });

            window.addEventListener('resize', updateTabbar, {
                passive: true
            });

            updateTabbar();
        }
    }


    // =====================================================
    // HEADER CATEGORY DROPDOWN
    // =====================================================

    function initHeaderCategoryDropdown() {
        const dropdown = document.getElementById('headerCategoryDropdown');

        if (!dropdown || dropdown.dataset.initialized === 'true') return;

        const button = dropdown.querySelector('#headerCategoryButton');
        const menuCategory = dropdown.querySelector('#headerCategoryMenu');
        const arrow = dropdown.querySelector('#headerCategoryArrow');
        const valueInput = dropdown.querySelector('#headerCategoryValue');
        const label = dropdown.querySelector('#headerCategoryLabel');

        const options = Array.from(
            dropdown.querySelectorAll('.category-option')
        );

        if (!button || !menuCategory || !valueInput || !label || options.length === 0) {
            return;
        }

        dropdown.dataset.initialized = 'true';

        let isOpen = false;
        let selectedOption = null;

        // ---------------------------------------------
        // Dropdown state
        // ---------------------------------------------

        const setOpen = (open, focusOption = false) => {
            isOpen = open;

            menuCategory.classList.toggle('invisible', !open);
            menuCategory.classList.toggle('opacity-0', !open);
            menuCategory.classList.toggle('translate-y-2', !open);

            menuCategory.classList.toggle('visible', open);
            menuCategory.classList.toggle('opacity-100', open);
            menuCategory.classList.toggle('translate-y-0', open);

            button.setAttribute('aria-expanded', String(open));

            arrow?.classList.toggle('rotate-180', open);

            if (open && focusOption) {
                (selectedOption || options[0])?.focus();
            }
        };

        // ---------------------------------------------
        // Select option
        // ---------------------------------------------

        const selectOption = (option, shouldFocus = true) => {
            if (!options.includes(option)) return;

            selectedOption = option;

            valueInput.value = option.dataset.value ?? '';
            label.textContent = option.dataset.label ?? 'Tất cả';

            options.forEach(item => {
                const selected = item === option;

                item.setAttribute('aria-selected', String(selected));
                item.classList.toggle('bg-[#edf7ef]', selected);

                item.querySelector('.category-check')
                    ?.classList.toggle('hidden', !selected);

                const title = item.querySelector(
                    'span:nth-child(2) span:first-child'
                );

                if (title) {
                    title.classList.toggle('font-semibold', selected);
                    title.classList.toggle('font-medium', !selected);
                }
            });

            setOpen(false);

            if (shouldFocus) button.focus();
        };

        // ---------------------------------------------
        // Button events
        // ---------------------------------------------

        button.addEventListener('click', () => {
            setOpen(!isOpen, !isOpen);
        });

        button.addEventListener('keydown', event => {
            if (
                event.key === 'ArrowDown' ||
                event.key === 'Enter' ||
                event.key === ' '
            ) {
                event.preventDefault();

                if (!isOpen) {
                    setOpen(true, true);
                } else {
                    (selectedOption || options[0]).focus();
                }
            }

            if (event.key === 'Escape' && isOpen) {
                event.preventDefault();
                setOpen(false);
            }
        });

        // ---------------------------------------------
        // Option events
        // ---------------------------------------------

        options.forEach((option, index) => {
            option.setAttribute('tabindex', '-1');

            option.addEventListener('click', () => {
                selectOption(option);
            });

            option.addEventListener('keydown', event => {
                let nextIndex = index;

                switch (event.key) {
                    case 'ArrowDown':
                        nextIndex = (index + 1) % options.length;
                        break;

                    case 'ArrowUp':
                        nextIndex = (index - 1 + options.length) % options.length;
                        break;

                    case 'Home':
                        nextIndex = 0;
                        break;

                    case 'End':
                        nextIndex = options.length - 1;
                        break;

                    case 'Enter':
                    case ' ':
                        event.preventDefault();
                        selectOption(option);
                        return;

                    case 'Escape':
                        event.preventDefault();
                        setOpen(false);
                        button.focus();
                        return;

                    case 'Tab':
                        setOpen(false);
                        return;

                    default:
                        return;
                }

                event.preventDefault();
                options[nextIndex].focus();
            });
        });

        // ---------------------------------------------
        // Click outside
        // ---------------------------------------------

        document.addEventListener('click', event => {
            if (!dropdown.contains(event.target)) {
                setOpen(false);
            }
        });

        // ---------------------------------------------
        // Restore category from URL
        // ---------------------------------------------

        const params = new URLSearchParams(window.location.search);
        const currentValue = params.get('categoryId');

        const initialOption = currentValue !== null
            ? options.find(option => option.dataset.value === currentValue)
            : options.find(option => option.dataset.value === '');

        selectOption(initialOption || options[0], false);
    }


    // =====================================================
    // MOBILE SEARCH POPUP
    // =====================================================

    function initMobileSearch() {
        const popup = document.getElementById('mobileSearchPopup');
        const panel = document.getElementById('mobileSearchPanel');
        const closeButton = document.getElementById('mobileSearchClose');
        const searchInput = document.getElementById('mobileSearchKeyword');

        const openButtons = document.querySelectorAll(
            '[data-mobile-search-open]'
        );

        if (!popup || !panel || !closeButton) return;

        let lastTrigger = null;

        function openPopup(event) {
            lastTrigger = event.currentTarget;

            popup.classList.add('active');
            popup.setAttribute('aria-hidden', 'false');

            openButtons.forEach(button => {
                button.setAttribute('aria-expanded', 'true');
            });

            panel.classList.remove('-translate-y-3');
            panel.classList.add('translate-y-0');

            isMobileSearchOpen = true;
            syncBodyScrollLock();

            requestAnimationFrame(() => {
                searchInput?.focus();
            });
        }

        function closePopup() {
            popup.classList.remove('active');
            popup.setAttribute('aria-hidden', 'true');

            openButtons.forEach(button => {
                button.setAttribute('aria-expanded', 'false');
            });

            panel.classList.remove('translate-y-0');
            panel.classList.add('-translate-y-3');

            isMobileSearchOpen = false;
            syncBodyScrollLock();

            if (lastTrigger?.isConnected) {
                lastTrigger.focus();
            }
        }

        openButtons.forEach(button => {
            button.setAttribute('aria-expanded', 'false');
            button.addEventListener('click', openPopup);
        });

        closeButton.addEventListener('click', closePopup);

        popup.addEventListener('click', event => {
            if (event.target === popup) {
                closePopup();
            }
        });

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && isMobileSearchOpen) {
                closePopup();
            }
        });

        // Đóng popup khi chuyển sang desktop (lg).
        window.addEventListener('resize', () => {
            if (
                window.matchMedia('(min-width: 1024px)').matches &&
                isMobileSearchOpen
            ) {
                closePopup();
            }
        });
    }


    // =====================================================
    // PRELOADER
    // =====================================================

    function initPreloader() {
        const preloader = document.querySelector('.preloader');

        if (!preloader) return;

        let isHidden = false;

        function hidePreloader() {
            if (isHidden) return;

            isHidden = true;
            preloader.classList.add('is-hidden');

            setTimeout(() => {
                preloader.remove();
            }, 550);
        }

        window.addEventListener('load', hidePreloader, {
            once: true
        });

        if (document.readyState === 'complete') {
            requestAnimationFrame(hidePreloader);
        }

        setTimeout(hidePreloader, 15000);
    }


    // =====================================================
    // SCROLL TO TOP
    // =====================================================

    function initScrollToTop() {
        const scrollTopButton = document.getElementById('scrollTop');
        const progressCircle = document.getElementById('scrollProgress');

        if (!scrollTopButton || !progressCircle) return;

        const circumference = 2 * Math.PI * 48;
        const showOffset = 300;

        let ticking = false;

        progressCircle.style.strokeDasharray = circumference;
        progressCircle.style.strokeDashoffset = circumference;

        const updateScroll = () => {
            const scrollTop = window.scrollY;

            const scrollHeight =
                document.documentElement.scrollHeight - window.innerHeight;

            const progress = scrollHeight > 0
                ? Math.min(scrollTop / scrollHeight, 1)
                : 0;

            progressCircle.style.strokeDashoffset =
                circumference * (1 - progress);

            const isVisible = scrollTop > showOffset;

            scrollTopButton.classList.toggle('visible', isVisible);
            scrollTopButton.classList.toggle('invisible', !isVisible);
            scrollTopButton.classList.toggle('translate-y-0', isVisible);
            scrollTopButton.classList.toggle('translate-y-4', !isVisible);
            scrollTopButton.classList.toggle('opacity-100', isVisible);
            scrollTopButton.classList.toggle('opacity-0', !isVisible);

            if (!isVisible && document.activeElement === scrollTopButton) {
                scrollTopButton.blur();
            }

            scrollTopButton.setAttribute(
                'aria-hidden',
                String(!isVisible)
            );

            scrollTopButton.tabIndex = isVisible ? 0 : -1;

            ticking = false;
        };

        window.addEventListener('scroll', () => {
            if (!ticking) {
                requestAnimationFrame(updateScroll);
                ticking = true;
            }
        }, {
            passive: true
        });

        window.addEventListener('resize', updateScroll, {
            passive: true
        });

        scrollTopButton.addEventListener('click', () => {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });

        updateScroll();
    }


    // =====================================================
    // INITIALIZE
    // =====================================================

    initMobileMenu();
    initMobileTabbar();
    initHeaderCategoryDropdown();
    initMobileSearch();
    initPreloader();
    initScrollToTop();

});
