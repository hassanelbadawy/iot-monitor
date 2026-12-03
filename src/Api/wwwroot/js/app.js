const MAX_TEMP = 70;   // نفس حدود TelemetryRules في C#
const MAX_VIB = 0.45;
const REFRESH_MS = 2000;
const COLORS = ['#1f77b4', '#ff7f0e', '#2ca02c', '#9467bd', '#8c564b'];

const chart = new Chart(document.getElementById('chart'), {
  type: 'line',
  data: { labels: [], datasets: [] },
  options: {
    animation: false,
    scales: { y: { title: { display: true, text: '°C' } } }
  }
});

async function getJson(url) {
  const res = await fetch(url);
  if (!res.ok) throw new Error(`${url} -> ${res.status}`);
  return res.json();
}

const fmtTime = iso => new Date(iso).toLocaleTimeString();
function fmtAge(seconds) {
  if (seconds < 60) return `${Math.round(seconds)} sec ago`;
  if (seconds < 3600) return `${Math.round(seconds / 60)} min ago`;
  return `${Math.round(seconds / 3600)} h ago`;
}

const OFFLINE_AFTER_SEC = 10;   // لو آخر قراءة أقدم من كده، الجهاز يعتبر متوقف

function renderCards(devices) {
  const container = document.getElementById('cards');
  container.replaceChildren(...devices.map(d => {
    const ageSec = (Date.now() - new Date(d.timestamp)) / 1000;
    const offline = ageSec > OFFLINE_AFTER_SEC;
    const bad = d.temperature > MAX_TEMP || d.vibration > MAX_VIB;

    const card = document.createElement('div');
    card.className = 'card';
    if (offline) card.classList.add('offline');   // الـ offline أهم من الـ alert
    else if (bad) card.classList.add('alert');

    const title = document.createElement('h3');
    title.textContent = d.deviceId;
    const temp = document.createElement('div');
    temp.textContent = `Temperature: ${d.temperature} °C`;
    const vib = document.createElement('div');
    vib.textContent = `Vibration: ${d.vibration}`;
    const ts = document.createElement('div');
    ts.className = 'muted';
    ts.textContent = offline
      ? `Offline (last seen ${fmtAge(ageSec)})`
      : fmtTime(d.timestamp);

    card.append(title, temp, vib, ts);
    return card;
  }));
}

async function renderChart(ids) {
  const series = await Promise.all(
    ids.map(id => getJson(`/api/devices/${encodeURIComponent(id)}/readings?limit=30`)));
  series.forEach(s => s.reverse());   // الـ API بيرجّع الأحدث الأول، والرسم محتاج الأقدم الأول

  const longest = series.reduce((a, b) => (b.length > a.length ? b : a), []);
  chart.data.labels = longest.map(r => fmtTime(r.timestamp));
  chart.data.datasets = ids.map((id, i) => ({
    label: id,
    data: series[i].map(r => r.temperature),
    borderColor: COLORS[i % COLORS.length],
    tension: 0.3,
    pointRadius: 0
  }));
  chart.update();
}

function renderAlerts(alerts) {
  const body = document.getElementById('alerts');
  body.replaceChildren(...alerts.map(a => {
    const tr = document.createElement('tr');
    for (const text of [fmtTime(a.timestamp), a.deviceId, a.message]) {
      const td = document.createElement('td');
      td.textContent = text;
      tr.append(td);
    }
    return tr;
  }));
}

async function refresh() {
  try {
    const devices = (await getJson('/api/devices'))
      .sort((a, b) => a.deviceId.localeCompare(b.deviceId));
    renderCards(devices);
    await renderChart(devices.map(d => d.deviceId));
    renderAlerts(await getJson('/api/alerts?limit=10'));
    document.getElementById('status').textContent =
      'Updated ' + new Date().toLocaleTimeString();
  } catch (e) {
    document.getElementById('status').textContent = 'Connection problem: ' + e.message;
  }
}

refresh();
setInterval(refresh, REFRESH_MS);