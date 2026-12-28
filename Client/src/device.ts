export function device() {
  const nav = navigator as any,
    agent = navigator.userAgent;
  const browser =
    agent.match(/(Edg|OPR)\/([\d.]+)/) || agent.match(/(Firefox|CriOS|Chrome|Version)\/([\d.]+)/);
  const os = agent.match(/Windows NT [\d.]+|Android [\d.]+|iPhone OS [\d_]+|Mac OS X [\d_]+|Linux/);
  return {
    category: /iPad|Tablet/.test(agent)
      ? 'Tablet'
      : /Mobile|iPhone/.test(agent)
        ? 'Mobile'
        : 'Desktop or laptop',
    os: os?.[0] || 'Unknown',
    browser: browser ? browser[0].replace('Version', 'Safari') : 'Unknown',
    engine: /Firefox/.test(agent)
      ? 'Gecko'
      : /iPhone|iPad/.test(agent)
        ? 'WebKit'
        : /Chrome/.test(agent)
          ? 'Blink'
          : /Safari/.test(agent)
            ? 'WebKit'
            : 'Unknown',
    model: nav.userAgentData?.model || 'Unknown',
    screen: screen.width + ' × ' + screen.height,
    viewport: innerWidth + ' × ' + innerHeight,
    language: nav.language,
    zone: Intl.DateTimeFormat().resolvedOptions().timeZone,
    orientation: screen.orientation?.type || 'Unknown',
    touch: navigator.maxTouchPoints ? 'Yes' : 'No',
    connection: nav.connection?.effectiveType || 'Unknown',
    version: 'V4.0',
  };
}
