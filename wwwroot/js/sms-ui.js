(function () {
  'use strict';

  document.addEventListener('DOMContentLoaded', function () {
    // Sticky navbar shadow
    var navbar = document.querySelector('.sms-navbar');
    if (navbar) {
      var toggleNavShadow = function () {
        navbar.classList.toggle('scrolled', window.scrollY > 12);
      };
      toggleNavShadow();
      window.addEventListener('scroll', toggleNavShadow, { passive: true });
    }

    // Top bar INR / USD currency switcher + Monthly / Yearly billing cycle switcher
    var currencyBtns = Array.prototype.slice.call(document.querySelectorAll('.sms-currency-btn'));
    var billingBtns = Array.prototype.slice.call(document.querySelectorAll('.sms-billing-btn'));

    function getCurrency() {
      try { return localStorage.getItem('sms_currency') === 'USD' ? 'USD' : 'INR'; } catch (e) { return 'INR'; }
    }

    function getBillingCycle() {
      try { return localStorage.getItem('sms_billing_cycle') === 'monthly' ? 'monthly' : 'yearly'; } catch (e) { return 'yearly'; }
    }

    function updatePricingCards(currency, cycle) {
      var isUsd = currency === 'USD';
      var isYearly = cycle === 'yearly';

      document.querySelectorAll('[data-yearly-perks]').forEach(function (perksEl) {
        perksEl.classList.toggle('d-none', !isYearly);
      });

      document.querySelectorAll('[data-monthly-perks]').forEach(function (perksEl) {
        perksEl.classList.toggle('d-none', isYearly);
      });

      document.querySelectorAll('.sms-price-box').forEach(function (box) {
        if (box.getAttribute('data-custom-quote') === 'true') {
          var fallbackVal = isUsd ? box.getAttribute('data-usd') : box.getAttribute('data-inr');
          var valEl = box.querySelector('.sms-price-value');
          if (valEl && fallbackVal) valEl.textContent = fallbackVal;
          return;
        }

        if (!box.hasAttribute('data-inr-monthly')) {
          var nextText = isUsd ? box.getAttribute('data-usd') : box.getAttribute('data-inr');
          var valTarget = box.querySelector('.sms-price-value') || box;
          if (nextText && valTarget) valTarget.textContent = nextText;
          return;
        }

        var mInr = parseFloat(box.getAttribute('data-inr-monthly') || '0');
        var mUsd = parseFloat(box.getAttribute('data-usd-monthly') || '0');
        var strikeTopEl = box.querySelector('.sms-price-strike-top');
        var currencyEl = box.querySelector('.sms-price-currency');
        var numEl = box.querySelector('.sms-price-num');
        var unitEl = box.querySelector('.sms-price-unit');
        var periodEl = box.querySelector('.sms-price-period');

        if (isUsd) {
          var activeInrForUsd = isYearly ? mInr * 10 : mInr;
          var saveInrForUsd = activeInrForUsd * 0.25;
          var strikeInrForUsd = activeInrForUsd + saveInrForUsd;
          var activeUsd = activeInrForUsd / 75;
          var strikeUsd = strikeInrForUsd / 75;
          var usdFmt = { minimumFractionDigits: 2, maximumFractionDigits: 2 };

          if (strikeTopEl) strikeTopEl.textContent = '$' + strikeUsd.toLocaleString('en-US', usdFmt);
          if (currencyEl) currencyEl.textContent = '$';
          if (numEl) numEl.textContent = activeUsd.toLocaleString('en-US', usdFmt);
          if (unitEl) unitEl.textContent = isYearly ? '/ year' : '/ month';
          if (periodEl) {
            periodEl.classList.add('d-none');
            periodEl.textContent = '';
          }
        } else {
          var activeInr = Math.round(isYearly ? mInr * 10 : mInr);
          var saveInr = Math.round(activeInr * 0.25);
          var strikeInr = activeInr + saveInr;

          if (strikeTopEl) strikeTopEl.textContent = '₹' + strikeInr.toLocaleString('en-IN');
          if (currencyEl) currencyEl.textContent = '₹';
          if (numEl) numEl.textContent = activeInr.toLocaleString('en-IN');
          if (unitEl) unitEl.textContent = isYearly ? '/ year' : '/ month';
          if (periodEl) {
            periodEl.classList.add('d-none');
            periodEl.textContent = '';
          }
        }
      });

      document.querySelectorAll('[data-inr][data-usd]').forEach(function (el) {
        if (el.classList.contains('sms-price-box') || el.id === 'summary-package-price') return;
        var nextText = isUsd ? el.getAttribute('data-usd') : el.getAttribute('data-inr');
        var valTarget = el.querySelector('.sms-price-value') || el;
        if (nextText && valTarget) valTarget.textContent = nextText;
      });
    }

    function syncBillingLinks(cycle) {
      var chosen = cycle === 'monthly' ? 'monthly' : 'yearly';
      document.querySelectorAll('[data-billing-link]').forEach(function (link) {
        var rawHref = link.getAttribute('href');
        if (!rawHref) return;
        try {
          var parsed = new URL(rawHref, window.location.origin);
          parsed.searchParams.set('billing', chosen);
          link.setAttribute('href', parsed.pathname + parsed.search + parsed.hash);
        } catch (e) {}
      });
    }

    function applyCurrency(currency) {
      var chosen = currency === 'USD' ? 'USD' : 'INR';
      try { localStorage.setItem('sms_currency', chosen); } catch (e) {}

      currencyBtns.forEach(function (btn) {
        var isTarget = btn.getAttribute('data-currency') === chosen;
        btn.classList.toggle('active', isTarget);
        btn.classList.toggle('btn-primary', isTarget);
        btn.classList.toggle('btn-outline-primary', !isTarget);
        btn.classList.toggle('text-white', !isTarget);
        btn.setAttribute('aria-pressed', isTarget ? 'true' : 'false');
      });

      updatePricingCards(chosen, getBillingCycle());
    }

    function applyBillingCycle(cycle) {
      var chosen = cycle === 'monthly' ? 'monthly' : 'yearly';
      try { localStorage.setItem('sms_billing_cycle', chosen); } catch (e) {}

      billingBtns.forEach(function (btn) {
        var isTarget = btn.getAttribute('data-billing-cycle') === chosen;
        btn.classList.toggle('active', isTarget);
        btn.setAttribute('aria-pressed', isTarget ? 'true' : 'false');
        if (btn.closest('#sms-calculator-card')) {
          btn.classList.toggle('btn-info', isTarget);
          btn.classList.toggle('text-white', isTarget);
          btn.classList.toggle('btn-outline-light', !isTarget);
        }
      });

      updatePricingCards(getCurrency(), chosen);
      syncBillingLinks(chosen);
      if (typeof updateCalculatorEstimate === 'function') {
        updateCalculatorEstimate();
      }
    }

    if (currencyBtns.length > 0 || billingBtns.length > 0) {
      applyCurrency(getCurrency());
      applyBillingCycle(getBillingCycle());

      currencyBtns.forEach(function (btn) {
        btn.addEventListener('click', function () {
          applyCurrency(btn.getAttribute('data-currency'));
          if (typeof updateCalculatorEstimate === 'function') {
            updateCalculatorEstimate();
          }
          if (typeof syncEnquiryBillingAndPrices === 'function') {
            syncEnquiryBillingAndPrices();
          }
        });
      });

      billingBtns.forEach(function (btn) {
        btn.addEventListener('click', function () {
          applyBillingCycle(btn.getAttribute('data-billing-cycle'));
        });
      });
    }

    // FAQ Tabs (category pills + search + accordion filtering)
    document.querySelectorAll('[data-sms-faq-root]').forEach(function (faqRoot) {
      var searchInput = faqRoot.querySelector('.sms-faq-search');
      var catPills = Array.prototype.slice.call(faqRoot.querySelectorAll('.sms-faq-cat-pill'));
      var faqItems = Array.prototype.slice.call(faqRoot.querySelectorAll('.faq-item-entry'));
      var emptyMsg = faqRoot.querySelector('.sms-faq-empty');

      function filterFaqs() {
        var query = searchInput ? searchInput.value.toLowerCase().trim() : '';
        var activeBtn = faqRoot.querySelector('.sms-faq-cat-pill.active');
        var activeCat = activeBtn ? activeBtn.getAttribute('data-category') : 'All FAQs';
        var visibleCount = 0;

        faqItems.forEach(function (item) {
          var itemCat = item.getAttribute('data-category') || '';
          var qText = (item.querySelector('.accordion-button')?.textContent || '').toLowerCase();
          var aText = (item.querySelector('.accordion-body')?.textContent || '').toLowerCase();

          var matchCat = activeCat === 'All FAQs' || activeCat === 'All' || itemCat === activeCat;
          var matchQuery = !query || qText.indexOf(query) !== -1 || aText.indexOf(query) !== -1;

          if (matchCat && matchQuery) {
            item.style.display = '';
            visibleCount++;
          } else {
            item.style.display = 'none';
          }
        });

        if (emptyMsg) {
          emptyMsg.classList.toggle('d-none', visibleCount > 0);
        }
      }

      catPills.forEach(function (pill, index) {
        pill.addEventListener('click', function () {
          catPills.forEach(function (p) {
            p.classList.remove('active');
            p.setAttribute('aria-selected', 'false');
          });
          pill.classList.add('active');
          pill.setAttribute('aria-selected', 'true');
          filterFaqs();
        });

        pill.addEventListener('keydown', function (e) {
          var delta = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
          if (delta !== 0) {
            e.preventDefault();
            var next = catPills[(index + delta + catPills.length) % catPills.length];
            next.focus();
            next.click();
          }
        });
      });

      if (searchInput) {
        searchInput.addEventListener('input', filterFaqs);
      }
    });

    // Interactive Mail Server Price Calculator
    var calcCard = document.getElementById('sms-calculator-card');
    var calcCatalogEl = document.getElementById('sms-calc-catalog-json');
    var calcPlatformSelect = document.getElementById('calc-platform-select');
    var calcPlanSelect = document.getElementById('calc-plan-select');
    var calcServers = document.getElementById('calc-servers-slider');
    var calcServersVal = document.getElementById('calc-servers-val');
    var calcCurrencySymbol = document.getElementById('calc-currency-symbol');
    var calcTotalPrice = document.getElementById('calc-total-price');
    var calcPeriodLabel = document.getElementById('calc-period-label');
    var calcApplyBtn = document.getElementById('calc-apply-btn');

    var calcCatalog = [];
    if (calcCatalogEl) {
      try { calcCatalog = JSON.parse(calcCatalogEl.textContent || '[]'); } catch (e) { calcCatalog = []; }
    }

    function updateCalculatorEstimate() {
      if (!calcCard || !calcPlatformSelect || !calcPlanSelect || !calcServers || calcCatalog.length === 0) return;

      var plat = calcCatalog.find(function (s) { return s.slug === calcPlatformSelect.value; }) || calcCatalog[0];
      var pkg = plat ? (plat.packages.find(function (p) { return p.slug === calcPlanSelect.value; }) || plat.packages[0]) : null;
      if (!plat || !pkg) return;

      var servers = parseInt(calcServers.value, 10) || 1;
      var activeCurrency = getCurrency();
      var isYearly = getBillingCycle() === 'yearly';

      if (calcServersVal) {
        calcServersVal.textContent = servers + ' ' + (servers === 1 ? 'Server' : 'Servers');
      }

      var isUsd = activeCurrency === 'USD';
      var baseInrTotal = (pkg.rateInr || 0) * servers;
      var activeInrTotal = isYearly ? baseInrTotal * 10 : baseInrTotal;

      var activeTotal = isUsd ? (activeInrTotal / 75) : Math.round(activeInrTotal);
      var locale = isUsd ? 'en-US' : 'en-IN';
      var fmtOpts = isUsd ? { minimumFractionDigits: 2, maximumFractionDigits: 2 } : undefined;
      var sym = isUsd ? '$' : '₹';

      if (calcCurrencySymbol) calcCurrencySymbol.textContent = sym;
      if (calcPeriodLabel) calcPeriodLabel.textContent = isYearly ? '/ year' : '/ month';

      if (calcTotalPrice) {
        calcTotalPrice.textContent = activeTotal.toLocaleString(locale, fmtOpts);
      }

      if (calcApplyBtn) {
        calcApplyBtn.setAttribute('href', '/contact?service=' + encodeURIComponent(plat.slug) + '&package=' + encodeURIComponent(pkg.slug) + '&servers=' + servers + '&billing=' + (isYearly ? 'yearly' : 'monthly') + '#contact-form');
      }
    }

    if (calcCard && calcServers) {
      calcPlanSelect?.addEventListener('change', updateCalculatorEstimate);
      calcServers.addEventListener('input', updateCalculatorEstimate);
      updateCalculatorEstimate();
    }

    // Contextual plan selection sync with CTA banner
    var ctaPlanPill = document.getElementById('cta-selected-plan-pill');
    var ctaPlanText = document.getElementById('cta-selected-plan-text');
    var ctaWriteBtn = document.getElementById('cta-write-btn');
    var ctaWaBtn = document.getElementById('cta-wa-btn');

    document.querySelectorAll('[data-select-plan]').forEach(function (trigger) {
      trigger.addEventListener('click', function () {
        var label = trigger.getAttribute('data-selected-plan') || trigger.getAttribute('data-select-plan');
        var pkgSlug = trigger.getAttribute('data-package-slug') || '';
        if (!label) return;

        if (ctaPlanPill && ctaPlanText) {
          ctaPlanText.textContent = 'Selected Configuration: ' + label;
          ctaPlanPill.classList.remove('d-none');
        }
        if (ctaWriteBtn) {
          ctaWriteBtn.setAttribute('href', '#contact-enquiry');
          var inPagePackage = document.getElementById('SelectedPackageSlug');
          var inPageBilling = document.getElementById('BillingCycle');
          var chosenCycle = getBillingCycle();
          if (inPageBilling) {
            inPageBilling.value = chosenCycle;
          }
          if (pkgSlug && inPagePackage) {
            var directOpt = Array.prototype.slice.call(inPagePackage.options).find(function (o) {
              return o.value === pkgSlug || o.value === pkgSlug + '|' + chosenCycle;
            });
            if (directOpt) {
              inPagePackage.value = directOpt.value;
            }
            inPagePackage.dispatchEvent(new Event('change'));
          } else if (typeof syncEnquiryBillingAndPrices === 'function') {
            syncEnquiryBillingAndPrices(chosenCycle);
          }
        }
        if (ctaWaBtn) {
          ctaWaBtn.setAttribute('href', 'https://wa.me/917401666633?text=' + encodeURIComponent('Hi SuperMailServers team, I would like to configure ' + label + ' for our SMTP / email campaign sending.'));
        }
      });
    });

    // Common Enquiry Form: dynamic Service -> Package -> Verified Price sync
    var enquiryForm = document.getElementById('smsEnquiryForm');
    var syncEnquiryBillingAndPrices = null;
    if (enquiryForm) {
      var catalogEl = document.getElementById('sms-catalog-json');
      var catalog = [];
      try { catalog = catalogEl ? JSON.parse(catalogEl.textContent || '[]') : []; } catch (e) { catalog = []; }
      var serviceSelect = document.getElementById('SelectedServiceSlug');
      var packageSelect = document.getElementById('SelectedPackageSlug');
      var billingCycleInput = document.getElementById('BillingCycle');
      var summaryService = document.getElementById('summary-service-name');
      var summaryPackage = document.getElementById('summary-package-name');
      var summaryPrice = document.getElementById('summary-package-price');
      var summaryInclusion = document.getElementById('summary-inclusion-note');

      function resolveEnquiryCycle(overrideCycle) {
        if (overrideCycle === 'monthly' || overrideCycle === 'yearly' || overrideCycle === 'both') {
          return overrideCycle;
        }
        if (billingCycleInput && (billingCycleInput.value === 'monthly' || billingCycleInput.value === 'yearly' || billingCycleInput.value === 'both')) {
          return billingCycleInput.value;
        }
        return 'both';
      }

      function formatEnquiryPackagePricing(pkg, currency, cycle) {
        var isUsd = currency === 'USD';
        var isYearly = cycle === 'yearly';

        if (!pkg || pkg.isQuoteOnly) {
          var qPrice = isUsd && pkg && pkg.usdPriceDisplay ? pkg.usdPriceDisplay : (pkg ? pkg.priceDisplay : '');
          return {
            priceText: qPrice,
            periodText: pkg ? pkg.billingPeriod : '',
            optionText: (pkg ? pkg.name : '') + ' (' + qPrice + ')'
          };
        }

        if (isUsd) {
          var baseInrForUsd = Number(pkg.rateInr || 0);
          var activeInrForUsd = isYearly ? baseInrForUsd * 10 : baseInrForUsd;
          var saveInrForUsd = activeInrForUsd * 0.25;
          var strikeInrForUsd = activeInrForUsd + saveInrForUsd;
          var usdFmt = { minimumFractionDigits: 2, maximumFractionDigits: 2 };
          var activeUsdText = (activeInrForUsd / 75).toLocaleString('en-US', usdFmt);
          var strikeUsdText = (strikeInrForUsd / 75).toLocaleString('en-US', usdFmt);
          var saveUsdText = (saveInrForUsd / 75).toLocaleString('en-US', usdFmt);
          var unitUsd = isYearly ? '/ year' : '/ month';
          return {
            priceText: '$' + activeUsdText + ' ' + unitUsd,
            periodText: 'Was $' + strikeUsdText + ' · Save $' + saveUsdText + ' (20% off)',
            optionText: pkg.name + ' ($' + activeUsdText + ' ' + unitUsd + ')'
          };
        }

        var mInr = Number(pkg.rateInr || 0);
        var activeInr = Math.round(isYearly ? mInr * 10 : mInr);
        var saveInr = Math.round(activeInr * 0.25);
        var strikeInr = activeInr + saveInr;
        var activeInrText = activeInr.toLocaleString('en-IN');
        var strikeInrText = strikeInr.toLocaleString('en-IN');
        var saveInrText = saveInr.toLocaleString('en-IN');
        var unitInr = isYearly ? '/ year' : '/ month';
        return {
          priceText: '₹' + activeInrText + ' ' + unitInr,
          periodText: 'Was ₹' + strikeInrText + ' · Save ₹' + saveInrText + ' (20% off)',
          optionText: pkg.name + ' (₹' + activeInrText + ' ' + unitInr + ')'
        };
      }

      function parsePackageSelection(rawVal) {
        if (!rawVal) return { slug: '', cycle: null };
        var idx = rawVal.indexOf('|');
        if (idx === -1) return { slug: rawVal, cycle: null };
        var slug = rawVal.slice(0, idx);
        var cycle = rawVal.slice(idx + 1);
        return {
          slug: slug,
          cycle: (cycle === 'monthly' || cycle === 'yearly') ? cycle : null
        };
      }

      function refreshPackageOptionLabels(currency, fallbackCycle) {
        if (!serviceSelect || !packageSelect) return;
        var svc = catalog.find(function (s) { return s.slug === serviceSelect.value; });
        if (!svc) return;
        Array.prototype.slice.call(packageSelect.options).forEach(function (opt) {
          var parsed = parsePackageSelection(opt.value);
          var pkg = svc.packages.find(function (p) { return p.slug === parsed.slug; });
          if (!pkg) return;
          if (parsed.cycle) {
            var formatted = formatEnquiryPackagePricing(pkg, currency, parsed.cycle);
            var labelCycle = parsed.cycle === 'yearly' ? 'Yearly' : 'Monthly';
            opt.textContent = pkg.name + ' — ' + labelCycle + ' (' + formatted.priceText + ')';
          } else {
            opt.textContent = formatEnquiryPackagePricing(pkg, currency, fallbackCycle).optionText;
          }
        });
      }

      function updateSummaryFromCatalog(overrideCycle) {
        if (!serviceSelect || !packageSelect) return;
        var svc = catalog.find(function (s) { return s.slug === serviceSelect.value; });
        if (!svc) return;
        var parsedSel = parsePackageSelection(packageSelect.value);
        var pkg = parsedSel.slug
          ? (svc.packages.find(function (p) { return p.slug === parsedSel.slug; }) || svc.packages[0])
          : svc.packages[0];
        if (!pkg) return;

        var activeCurrency = getCurrency();
        var rawCycle = overrideCycle || parsedSel.cycle || resolveEnquiryCycle();
        var activeCycle = rawCycle === 'both' ? 'yearly' : rawCycle;
        if (billingCycleInput) billingCycleInput.value = parsedSel.cycle ? parsedSel.cycle : (rawCycle === 'both' ? 'both' : activeCycle);

        var inrFormatted = formatEnquiryPackagePricing(pkg, 'INR', activeCycle);
        var usdFormatted = formatEnquiryPackagePricing(pkg, 'USD', activeCycle);
        var activeFormatted = activeCurrency === 'USD' ? usdFormatted : inrFormatted;

        if (summaryService) summaryService.textContent = svc.name;
        if (summaryPackage) summaryPackage.textContent = pkg.name;
        if (summaryPrice) {
          summaryPrice.setAttribute('data-inr', inrFormatted.priceText);
          summaryPrice.setAttribute('data-usd', usdFormatted.priceText);
          summaryPrice.innerHTML = formatCurrencySymbolsHtml(activeFormatted.priceText);
        }
        if (summaryInclusion) summaryInclusion.textContent = pkg.planInclusionBadge || '';
        refreshPackageOptionLabels(activeCurrency, activeCycle);
        renderCustomPackageDropdown();
      }

      function escapeHtml(text) {
        return String(text || '')
          .replace(/&/g, '&amp;')
          .replace(/</g, '&lt;')
          .replace(/>/g, '&gt;')
          .replace(/"/g, '&quot;')
          .replace(/'/g, '&#39;');
      }

      function formatCurrencySymbolsHtml(text) {
        return escapeHtml(text).replace(/([₹$])/g, '<span class="sms-curr-sym">$1</span>');
      }

      var customPkgDropdown = null;
      var customPkgToggle = null;
      var customPkgLabel = null;
      var customPkgMenu = null;

      function closeCustomPkgDropdown() {
        if (!customPkgDropdown || !customPkgToggle) return;
        customPkgDropdown.classList.remove('is-open');
        customPkgToggle.setAttribute('aria-expanded', 'false');
      }

      function openCustomPkgDropdown() {
        if (!customPkgDropdown || !customPkgToggle) return;
        customPkgDropdown.classList.add('is-open');
        customPkgToggle.setAttribute('aria-expanded', 'true');
        var selectedOpt = customPkgMenu?.querySelector('.sms-pkg-dropdown-option.is-selected');
        if (selectedOpt) {
          selectedOpt.scrollIntoView({ block: 'nearest' });
        }
      }

      function ensureCustomPackageDropdown() {
        if (customPkgDropdown || !packageSelect) return;

        customPkgDropdown = document.createElement('div');
        customPkgDropdown.className = 'sms-pkg-dropdown';

        customPkgToggle = document.createElement('button');
        customPkgToggle.type = 'button';
        customPkgToggle.className = 'sms-pkg-dropdown-toggle';
        customPkgToggle.setAttribute('aria-haspopup', 'listbox');
        customPkgToggle.setAttribute('aria-expanded', 'false');

        var labelFor = enquiryForm.querySelector('label[for="SelectedPackageSlug"]');
        if (labelFor) {
          if (!labelFor.id) labelFor.id = 'SelectedPackageSlugLabel';
          customPkgToggle.setAttribute('aria-labelledby', labelFor.id);
        }

        customPkgLabel = document.createElement('span');
        customPkgLabel.className = 'sms-pkg-dropdown-label';

        var chevron = document.createElement('i');
        chevron.className = 'bi bi-chevron-down sms-pkg-dropdown-chevron';
        chevron.setAttribute('aria-hidden', 'true');

        customPkgToggle.appendChild(customPkgLabel);
        customPkgToggle.appendChild(chevron);

        customPkgMenu = document.createElement('div');
        customPkgMenu.className = 'sms-pkg-dropdown-menu';
        customPkgMenu.setAttribute('role', 'listbox');

        customPkgDropdown.appendChild(customPkgToggle);
        customPkgDropdown.appendChild(customPkgMenu);

        packageSelect.classList.add('d-none');
        packageSelect.parentNode.insertBefore(customPkgDropdown, packageSelect.nextSibling);

        customPkgToggle.addEventListener('click', function () {
          if (customPkgDropdown.classList.contains('is-open')) {
            closeCustomPkgDropdown();
          } else {
            openCustomPkgDropdown();
          }
        });

        customPkgToggle.addEventListener('keydown', function (e) {
          if (e.key === 'ArrowDown' || e.key === 'ArrowUp' || e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            if (!customPkgDropdown.classList.contains('is-open')) {
              openCustomPkgDropdown();
            } else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
              var opts = Array.prototype.slice.call(customPkgMenu.querySelectorAll('.sms-pkg-dropdown-option'));
              if (opts.length === 0) return;
              var curIdx = opts.findIndex(function (el) { return el.classList.contains('is-selected'); });
              var nextIdx = e.key === 'ArrowDown'
                ? (curIdx + 1) % opts.length
                : (curIdx - 1 + opts.length) % opts.length;
              opts[nextIdx].click();
              openCustomPkgDropdown();
            }
          } else if (e.key === 'Escape') {
            closeCustomPkgDropdown();
          }
        });

        document.addEventListener('click', function (e) {
          if (customPkgDropdown && !customPkgDropdown.contains(e.target)) {
            closeCustomPkgDropdown();
          }
        });
      }

      function renderCustomPackageDropdown() {
        if (!packageSelect) return;
        ensureCustomPackageDropdown();
        if (!customPkgMenu || !customPkgLabel) return;

        var selectedOption = packageSelect.options[packageSelect.selectedIndex] || packageSelect.options[0];
        customPkgLabel.innerHTML = selectedOption ? formatCurrencySymbolsHtml(selectedOption.textContent) : '';

        customPkgMenu.innerHTML = '';

        function appendOptionButton(opt) {
          var btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'sms-pkg-dropdown-option' + (opt.selected ? ' is-selected' : '');
          btn.setAttribute('role', 'option');
          btn.setAttribute('aria-selected', opt.selected ? 'true' : 'false');
          btn.setAttribute('data-value', opt.value);

          var textSpan = document.createElement('span');
          textSpan.innerHTML = formatCurrencySymbolsHtml(opt.textContent);
          btn.appendChild(textSpan);

          if (opt.selected) {
            var chk = document.createElement('i');
            chk.className = 'bi bi-check2 sms-pkg-dropdown-check';
            chk.setAttribute('aria-hidden', 'true');
            btn.appendChild(chk);
          }

          btn.addEventListener('click', function () {
            packageSelect.value = opt.value;
            packageSelect.dispatchEvent(new Event('change'));
            closeCustomPkgDropdown();
            customPkgToggle?.focus();
          });

          customPkgMenu.appendChild(btn);
        }

        Array.prototype.slice.call(packageSelect.children).forEach(function (child) {
          if (child.tagName === 'OPTGROUP') {
            var hdr = document.createElement('div');
            hdr.className = 'sms-pkg-dropdown-group';
            hdr.textContent = child.label;
            customPkgMenu.appendChild(hdr);
            Array.prototype.slice.call(child.children).forEach(function (opt) {
              if (opt.tagName === 'OPTION') appendOptionButton(opt);
            });
          } else if (child.tagName === 'OPTION') {
            appendOptionButton(child);
          }
        });
      }

      function repopulatePackages() {
        if (!serviceSelect || !packageSelect) return;
        var svc = catalog.find(function (s) { return s.slug === serviceSelect.value; });
        if (!svc) return;
        var activeCurrency = getCurrency();
        var formCycle = isSplitDropdownMode ? 'both' : resolveEnquiryCycle();
        var hasPriced = svc.packages.some(function (p) { return !p.isQuoteOnly; });
        packageSelect.innerHTML = '';

        if (formCycle === 'both' && hasPriced) {
          var monthlyGroup = document.createElement('optgroup');
          monthlyGroup.label = 'Monthly Packages';
          svc.packages.forEach(function (pkg, idx) {
            var opt = document.createElement('option');
            opt.value = pkg.slug + '|monthly';
            opt.textContent = pkg.name + ' — Monthly (' + formatEnquiryPackagePricing(pkg, activeCurrency, 'monthly').priceText + ')';
            if (idx === 0) opt.selected = true;
            monthlyGroup.appendChild(opt);
          });
          packageSelect.appendChild(monthlyGroup);

          var yearlyGroup = document.createElement('optgroup');
          yearlyGroup.label = 'Yearly Packages';
          svc.packages.forEach(function (pkg) {
            var opt = document.createElement('option');
            opt.value = pkg.slug + '|yearly';
            opt.textContent = pkg.name + ' — Yearly (' + formatEnquiryPackagePricing(pkg, activeCurrency, 'yearly').priceText + ')';
            yearlyGroup.appendChild(opt);
          });
          packageSelect.appendChild(yearlyGroup);
          updateSummaryFromCatalog('monthly');
        } else {
          var effectiveCycle = formCycle === 'both' ? 'yearly' : formCycle;
          svc.packages.forEach(function (pkg, idx) {
            var opt = document.createElement('option');
            opt.value = pkg.slug;
            opt.textContent = formatEnquiryPackagePricing(pkg, activeCurrency, effectiveCycle).optionText;
            if (idx === 0) opt.selected = true;
            packageSelect.appendChild(opt);
          });
          updateSummaryFromCatalog(effectiveCycle);
        }
      }

      syncEnquiryBillingAndPrices = function (overrideCycle) {
        updateSummaryFromCatalog(overrideCycle);
      };

      // Honour ?billing=monthly|yearly when arriving via a package/calculator CTA; otherwise show separate monthly & yearly groups
      var urlBillingParam = null;
      try {
        urlBillingParam = new URLSearchParams(window.location.search).get('billing');
      } catch (e) {}
      var isSplitDropdownMode = !(urlBillingParam === 'monthly' || urlBillingParam === 'yearly');
      if (!isSplitDropdownMode) {
        if (billingCycleInput) billingCycleInput.value = urlBillingParam;
      } else {
        if (billingCycleInput) billingCycleInput.value = 'both';
      }

      if (serviceSelect && serviceSelect.tagName === 'SELECT') {
        serviceSelect.addEventListener('change', repopulatePackages);
      }
      if (packageSelect) {
        packageSelect.addEventListener('change', function () {
          updateSummaryFromCatalog();
        });
      }

      updateSummaryFromCatalog();
    }

    // Mail Management: preselect Support Level when jumping to same-page form
    document.querySelectorAll('[data-management-level]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var level = btn.getAttribute('data-management-level');
        var levelSelect = document.getElementById('SupportLevel');
        if (level && levelSelect) {
          levelSelect.value = level;
        }
      });
    });
  });
})();
