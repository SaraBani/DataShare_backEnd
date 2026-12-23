// Test de charge de l'API DataShare, avec k6 (https://k6.io).
// L'API doit être lancée. Commande et explications : voir PERF.md.
import http from 'k6/http'
import { check, fail, sleep } from 'k6'

const API = (__ENV.API_URL || 'http://host.docker.internal:5000') + '/api/v1'
const PASSWORD = 'motdepasse-perf'
const USERS = 5 // au-delà, la limite de 10 essais par minute bloquerait l'inscription
const SMALL = new Uint8Array(1024 * 1024).buffer // 1 Mo

export const options = {
  scenarios: {
    // Usage normal : jusqu'à 20 utilisateurs en même temps
    usage: {
      executor: 'ramping-vus',
      exec: 'usage',
      stages: [
        { duration: '20s', target: 20 },
        { duration: '1m', target: 20 },
        { duration: '10s', target: 0 },
      ],
    },
    // Gros fichiers : un seul utilisateur, après le scénario précédent
    gros_fichier: {
      executor: 'per-vu-iterations',
      exec: 'bigFile',
      vus: 1,
      iterations: 3,
      startTime: '1m35s',
      maxDuration: '3m',
    },
  },
  // Les objectifs : le test échoue si l'un d'eux n'est pas atteint.
  thresholds: {
    'http_req_failed{scenario:usage}': ['rate<0.01'],
    'http_req_duration{name:connexion}': ['p(95)<1000'],
    'http_req_duration{name:envoi-1Mo}': ['p(95)<1000'],
    'http_req_duration{name:infos-lien}': ['p(95)<300'],
    'http_req_duration{name:telechargement-1Mo}': ['p(95)<500'],
    'http_req_duration{name:liste}': ['p(95)<300'],
    'http_req_duration{name:suppression}': ['p(95)<300'],
    'http_req_duration{name:envoi-50Mo}': ['max<10000'],
    'http_req_duration{name:telechargement-50Mo}': ['max<10000'],
  },
}

const json = { headers: { 'Content-Type': 'application/json' } }

// Une seule fois au début : créer les comptes de test et se connecter.
export function setup() {
  const tokens = []
  for (let i = 0; i < USERS; i++) {
    const email = `perf-${Date.now()}-${i}@example.com`
    const body = JSON.stringify({ email, password: PASSWORD })
    if (http.post(`${API}/auth/register`, body, json).status !== 201) fail('inscription impossible')
    const login = http.post(`${API}/auth/login`, body, { ...json, tags: { name: 'connexion' } })
    if (login.status !== 200) fail('connexion impossible')
    tokens.push(login.json('accessToken'))
  }
  return { tokens }
}

// Envoie un fichier, le télécharge par son lien, puis le supprime.
function shareAndDelete(token, content, size) {
  const auth = { Authorization: `Bearer ${token}` }

  const upload = http.post(
    `${API}/files`,
    { file: http.file(content, `perf-${size}.bin`, 'application/octet-stream'), expiresInDays: '1' },
    { headers: auth, tags: { name: `envoi-${size}` } },
  )
  if (!check(upload, { 'envoi : 201': (r) => r.status === 201 })) return
  const id = upload.json('id')
  const link = upload.json('shareUrl').split('/d/')[1]

  check(http.get(`${API}/links/${link}`, { tags: { name: 'infos-lien' } }), {
    'infos : 200': (r) => r.status === 200,
  })
  check(http.get(`${API}/links/${link}/content`, { responseType: 'none', tags: { name: `telechargement-${size}` } }), {
    'téléchargement : 200': (r) => r.status === 200,
  })
  check(http.get(`${API}/files`, { headers: auth, tags: { name: 'liste' } }), {
    'liste : 200': (r) => r.status === 200,
  })
  check(http.del(`${API}/files/${id}`, null, { headers: auth, tags: { name: 'suppression' } }), {
    'suppression : 204': (r) => r.status === 204,
  })
}

export function usage(data) {
  shareAndDelete(data.tokens[(__VU - 1) % USERS], SMALL, '1Mo')
  sleep(1) // le temps qu'un vrai utilisateur lise la page
}

export function bigFile(data) {
  shareAndDelete(data.tokens[0], new Uint8Array(50 * 1024 * 1024).buffer, '50Mo')
}
