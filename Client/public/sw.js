const cacheName = 'praga-static-3.0.1';
const safe = ['/offline.html', '/install-192.png', '/install-512.png', '/forge.svg', '/peak.svg'];
self.addEventListener('install', (e) =>
  e.waitUntil(
    caches
      .open(cacheName)
      .then((c) => c.addAll(safe))
      .then(() => self.skipWaiting()),
  ),
);
self.addEventListener('activate', (e) =>
  e.waitUntil(
    (async () => {
      for (const key of await caches.keys())
        if (key.startsWith('praga-static-') && key !== cacheName) await caches.delete(key);
      await self.clients.claim();
    })(),
  ),
);
self.addEventListener('fetch', (e) => {
  const u = new URL(e.request.url);
  if (
    u.origin !== location.origin ||
    e.request.method !== 'GET' ||
    u.search ||
    /^\/(api|board|admin)(\/|$)/.test(u.pathname)
  )
    return;
  if (e.request.mode === 'navigate')
    e.respondWith(fetch(e.request).catch(() => caches.match('/offline.html')));
  else if (safe.includes(u.pathname))
    e.respondWith(caches.match(e.request).then((found) => found || fetch(e.request)));
});
self.addEventListener('push', (e) =>
  e.waitUntil(
    self.registration.showNotification('PraGa Test', {
      body: 'You have a study reminder. Open the app to review it.',
      icon: '/install-192.png',
      tag: 'study',
    }),
  ),
);
self.addEventListener('notificationclick', (e) => {
  e.notification.close();
  e.waitUntil(clients.openWindow('/#/dashboard'));
});
