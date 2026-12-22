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

      document.querySelectorAll('[data-max-save-inr][data-max-save-usd]').forEach(function (saveEl) {
        saveEl.textContent = isUsd
          ? saveEl.getAttribute('data-max-save-usd')
          : saveEl.getAttribute('data-max-save-inr');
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

        var unitLabel = box.getAttribute('data-unit-label') || 'server';
        var mInr = parseFloat(box.getAttribute('data-inr-monthly') || '0');
        var mUsd = parseFloat(box.getAttribute('data-usd-monthly') || '0');
        var amountEl = box.querySelector('.sms-price-amount');
        var unitEl = box.querySelector('.sms-price-unit');
        var billedEl = box.querySelector('.sms-price-billed');
        var saveEl = box.querySelector('.sms-save-pill');
        var periodEl = box.querySelector('.sms-price-period');

        if (isUsd) {
          var annUsd = mUsd * 10;
          var fullUsd = mUsd * 12;
          var saveUsd = fullUsd - annUsd;
          var effUsd = annUsd / 12;

          if (isYearly) {
            if (amountEl) amountEl.textContent = '$' + effUsd.toFixed(2);
            if (unitEl) unitEl.textContent = '/ ' + unitLabel + ' / month';
            if (billedEl) {
              billedEl.classList.remove('d-none');
              billedEl.innerHTML = 'Billed $' + annUsd.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ' / year <span class="sms-price-strike">($' + fullUsd.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ')</span>';
            }
            if (saveEl) {
              saveEl.classList.remove('d-none');
              saveEl.innerHTML = '<i class="bi bi-tag-fill"></i><span>Save $' + saveUsd.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ' — 2 months free (17% off)</span>';
            }
            if (periodEl) periodEl.textContent = 'Excl. taxes · Paid annually';
          } else {
            if (amountEl) amountEl.textContent = '$' + mUsd.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
            if (unitEl) unitEl.textContent = '/ ' + unitLabel + ' / month';
            if (billedEl) billedEl.classList.add('d-none');
            if (saveEl) {
              saveEl.classList.remove('d-none');
              saveEl.innerHTML = '<i class="bi bi-info-circle"></i><span>Switch to Yearly to save 17% (2 months free)</span>';
            }
            if (periodEl) periodEl.textContent = 'Excl. taxes · Billed monthly';
          }
        } else {
          var annInr = mInr * 10;
          var fullInr = mInr * 12;
          var saveInr = fullInr - annInr;
          var effInr = Math.round(annInr / 12);

          if (isYearly) {
            if (amountEl) amountEl.textContent = '₹' + effInr.toLocaleString('en-IN');
            if (unitEl) unitEl.textContent = '/ ' + unitLabel + ' / month';
            if (billedEl) {
              billedEl.classList.remove('d-none');
              billedEl.innerHTML = 'Billed ₹' + Math.round(annInr).toLocaleString('en-IN') + ' / year <span class="sms-price-strike">(₹' + Math.round(fullInr).toLocaleString('en-IN') + ')</span>';
            }
            if (saveEl) {
              saveEl.classList.remove('d-none');
              saveEl.innerHTML = '<i class="bi bi-tag-fill"></i><span>Save ₹' + Math.round(saveInr).toLocaleString('en-IN') + ' — 2 months free (17% off)</span>';
            }
            if (periodEl) periodEl.textContent = 'Excl. 18% GST · Paid annually';
          } else {
            var dispInr = mInr.toLocaleString('en-IN', { minimumFractionDigits: Number.isInteger(mInr) ? 0 : 2, maximumFractionDigits: 2 });
            if (amountEl) amountEl.textContent = '₹' + dispInr;
            if (unitEl) unitEl.textContent = '/ ' + unitLabel + ' / month';
            if (billedEl) billedEl.classList.add('d-none');
            if (saveEl) {
              saveEl.classList.remove('d-none');
              saveEl.innerHTML = '<i class="bi bi-info-circle"></i><span>Switch to Yearly to save 17% (2 months free)</span>';
            }
            if (periodEl) periodEl.textContent = 'Excl. 18% GST · Billed monthly';
          }
        }
      });

      document.querySelectorAll('[data-inr][data-usd]').forEach(function (el) {
        if (el.classList.contains('sms-price-box')) return;
        var nextText = isUsd ? el.getAttribute('data-usd') : el.getAttribute('data-inr');
        var valTarget = el.querySelector('.sms-price-value') || el;
        if (nextText && valTarget) valTarget.textContent = nextText;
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
    var calcYearlyTotal = document.getElementById('calc-yearly-total');
    var calcRecPlan = document.getElementById('calc-rec-plan');
    var calcPerUnit = document.getElementById('calc-per-unit');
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
      if (calcRecPlan) {
        calcRecPlan.textContent = plat.name + ' — ' + pkg.name;
      }

      var isUsd = activeCurrency === 'USD';
      var unitRate = isUsd ? (pkg.rateUsd || 0) : (pkg.rateInr || 0);
      var monthlySubtotal = unitRate * servers;
      var annualTotal = monthlySubtotal * 10;
      var fullAnnualTotal = monthlySubtotal * 12;
      var annualSave = fullAnnualTotal - annualTotal;
      var effMonthlyTotal = annualTotal / 12;

      if (calcCurrencySymbol) calcCurrencySymbol.textContent = isUsd ? '$' : '₹';
      if (calcPeriodLabel) calcPeriodLabel.textContent = isYearly ? '/ month (annual)' : '/ month';

      if (calcTotalPrice) {
        var dispTotal = isYearly ? effMonthlyTotal : monthlySubtotal;
        calcTotalPrice.textContent = isUsd
          ? dispTotal.toLocaleString('en-US', { minimumFractionDigits: Number.isInteger(dispTotal) ? 0 : 2, maximumFractionDigits: 2 })
          : Math.round(dispTotal).toLocaleString('en-IN');
      }

      if (calcYearlyTotal) {
        calcYearlyTotal.classList.remove('d-none');
        if (isYearly) {
          calcYearlyTotal.textContent = isUsd
            ? 'Billed $' + annualTotal.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ' / year (Save $' + annualSave.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ' — 2 months free)'
            : 'Billed ₹' + Math.round(annualTotal).toLocaleString('en-IN') + ' / year (Save ₹' + Math.round(annualSave).toLocaleString('en-IN') + ' — 2 months free)';
        } else {
          calcYearlyTotal.textContent = 'Monthly billing (Switch to Yearly for 2 months free)';
        }
      }

      if (calcPerUnit) {
        var unitText = isUsd ? pkg.usdPriceDisplay : pkg.priceDisplay;
        calcPerUnit.textContent = 'Base rate: ' + unitText + ' · ' + servers + ' ' + (servers === 1 ? 'server' : 'servers') + ' · ' + pkg.throughput + ' · ' + pkg.storage;
      }

      if (calcApplyBtn) {
        calcApplyBtn.setAttribute('href', '/contact?service=' + encodeURIComponent(plat.slug) + '&package=' + encodeURIComponent(pkg.slug) + '&servers=' + servers + '#contact-form');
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
          if (pkgSlug && inPagePackage) {
            inPagePackage.value = pkgSlug;
            inPagePackage.dispatchEvent(new Event('change'));
          }
        }
        if (ctaWaBtn) {
          ctaWaBtn.setAttribute('href', 'https://wa.me/917401666633?text=' + encodeURIComponent('Hi SuperMailServers team, I would like to configure ' + label + ' for our SMTP / email campaign sending.'));
        }
      });
    });

    // Common Enquiry Form: dynamic Service -> Package -> Verified Price sync
    var enquiryForm = document.getElementById('smsEnquiryForm');
    if (enquiryForm) {
      var catalogEl = document.getElementById('sms-catalog-json');
      var catalog = [];
      try { catalog = catalogEl ? JSON.parse(catalogEl.textContent || '[]') : []; } catch (e) { catalog = []; }
      var serviceSelect = document.getElementById('SelectedServiceSlug');
      var packageSelect = document.getElementById('SelectedPackageSlug');
      var summaryService = document.getElementById('summary-service-name');
      var summaryPackage = document.getElementById('summary-package-name');
      var summaryPrice = document.getElementById('summary-package-price');
      var summaryPeriod = document.getElementById('summary-billing-period');
      var summaryInclusion = document.getElementById('summary-inclusion-note');

      function updateSummaryFromCatalog() {
        if (!serviceSelect || !packageSelect) return;
        var svc = catalog.find(function (s) { return s.slug === serviceSelect.value; });
        if (!svc) return;
        var pkg = packageSelect.value
          ? (svc.packages.find(function (p) { return p.slug === packageSelect.value; }) || svc.packages[0])
          : svc.packages[0];
        if (!pkg) return;

        var activeCurrency = getCurrency();

        if (summaryService) summaryService.textContent = svc.name;
        if (summaryPackage) summaryPackage.textContent = pkg.name;
        if (summaryPrice) {
          summaryPrice.setAttribute('data-inr', pkg.priceDisplay);
          summaryPrice.setAttribute('data-usd', pkg.usdPriceDisplay || pkg.priceDisplay);
          summaryPrice.textContent = activeCurrency === 'USD' && pkg.usdPriceDisplay ? pkg.usdPriceDisplay : pkg.priceDisplay;
        }
        if (summaryPeriod) summaryPeriod.textContent = pkg.billingPeriod;
        if (summaryInclusion) summaryInclusion.textContent = pkg.planInclusionBadge || '';
      }

      function repopulatePackages() {
        if (!serviceSelect || !packageSelect) return;
        var svc = catalog.find(function (s) { return s.slug === serviceSelect.value; });
        if (!svc) return;
        packageSelect.innerHTML = '';
        svc.packages.forEach(function (pkg, idx) {
          var opt = document.createElement('option');
          opt.value = pkg.slug;
          opt.textContent = pkg.name + ' (' + pkg.priceDisplay + ')';
          if (idx === 0) opt.selected = true;
          packageSelect.appendChild(opt);
        });
        updateSummaryFromCatalog();
      }

      if (serviceSelect && serviceSelect.tagName === 'SELECT') {
        serviceSelect.addEventListener('change', repopulatePackages);
      }
      if (packageSelect) {
        packageSelect.addEventListener('change', updateSummaryFromCatalog);
      }

      updateSummaryFromCatalog();
    }
  });
})();
