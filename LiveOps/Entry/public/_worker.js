export default {
  fetch(request, env) {
    const path = new URL(request.url).pathname
    const read = request.method === 'GET' && (path === '/live' || /^\/media\/[a-f0-9]{64}\.(png|wav|mesh)$/.test(path))
    if (read || (request.method === 'POST' && path === '/claim')) return env.EVENTS.fetch(request)
    return new Response(null, { status: 404 })
  }
}
