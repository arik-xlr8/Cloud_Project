// Runs ONLY in the empty analytics document, never in the Angular window.
// No per-user browser ID: reports intentionally count aggregate events only.
(() => {
  if (window.parent === window) return;
  type TagWindow = Window & {dataLayer: unknown[]; gtag: (...args: unknown[]) => void};
  const tagWindow = window as unknown as TagWindow;
  let measurementId: string | undefined;
  const safePage = {page_location: new URL('/', location.href).href, page_referrer:'', page_title:'Tooth Fairy'};
  window.addEventListener('message', event => {
    const data = event.data;
    if (event.source !== window.parent || event.origin !== new URL(location.href).origin ||
        !data || Object.keys(data).sort().join(',') !== 'action,measurementId,type' ||
        data.type !== 'tf-app-action' || data.action !== 'dashboard_opened' ||
        typeof data.measurementId !== 'string' || !/^G-[A-Z0-9]+$/.test(data.measurementId)) return;
    if (measurementId && measurementId !== data.measurementId) return;
    if (!measurementId) {
      measurementId = data.measurementId;
      tagWindow.dataLayer = [];
      // gtag consumes an Arguments object, not a rest-parameter Array.
      // eslint-disable-next-line prefer-rest-params
      tagWindow.gtag = function() { tagWindow.dataLayer.push(arguments); };
      tagWindow.gtag('consent', 'default', {analytics_storage:'granted', ad_storage:'denied', ad_user_data:'denied', ad_personalization:'denied'});
      const settings = {
        ...safePage, send_page_view:false, allow_google_signals:false,
        allow_ad_personalization_signals:false, allow_interest_groups:false,
        client_id:'1.1', session_id:'1', session_number:1, ignore_referrer:true,
        cookie_prefix:'tf_analytics', cookie_domain:'none', cookie_expires:0,
        cookie_flags:'SameSite=Strict;Secure', cookie_update:false
      };
      tagWindow.gtag('set', settings);
      tagWindow.gtag('js', new Date());
      tagWindow.gtag('config', measurementId, settings);
      const script = document.createElement('script');
      script.async = true;
      script.referrerPolicy = 'no-referrer';
      script.src = 'https://www.googletagmanager.com/gtag/js?id=' + measurementId;
      document.head.appendChild(script);
    }
    tagWindow.gtag('event', 'app_action', {...safePage, action:'dashboard_opened', send_to:measurementId});
  });
  window.parent.postMessage('tf-analytics-ready', new URL(location.href).origin);
})();
