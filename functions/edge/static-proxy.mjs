// Optional custom-domain adapter. All application assets remain hosted on Azure.
// No API, cookies, authorization, clinical routes, query strings or request logs
// are forwarded to Azure. fetch validates the provider hostname's TLS certificate.
export default {
  async fetch(request, env) {
    const incoming=new URL(request.url);
    if(incoming.hostname!=='toothfairy.project-domain.site')return new Response('Not found',{status:404});
    if(!['GET','HEAD'].includes(request.method))return new Response('Method not allowed',{status:405,headers:{Allow:'GET, HEAD'}});
    if(incoming.pathname.startsWith('/api/'))return new Response('Not found',{status:404});
    const origin=new URL(env.AZURE_ORIGIN);
    if(origin.protocol!=='https:'||!/^tfweb[a-z0-9]+\.z\d+\.web\.core\.windows\.net$/.test(origin.hostname)||origin.pathname!=='/'||origin.search||origin.username||origin.password)throw new Error('Invalid Azure origin');
    const asset=/\.[a-z\d]{1,8}$/i.test(incoming.pathname);
    const path=asset?incoming.pathname:'/index.html';
    const upstream=await fetch(new URL(path,origin),{method:request.method,redirect:'error',headers:{Accept:asset?'*/*':'text/html'}});
    if(asset&&path!=='/auth-bridge.html'&&path!=='/index.html'&&(upstream.status===404||upstream.headers.get('Content-Type')?.includes('text/html')))return new Response('Not found',{status:404});
    const headers=new Headers(upstream.headers);headers.delete('Set-Cookie');headers.delete('Server');
    headers.set('Referrer-Policy','no-referrer');headers.set('X-Content-Type-Options','nosniff');headers.set('X-Frame-Options','DENY');
    headers.set('Strict-Transport-Security','max-age=31536000');
    headers.set('Cross-Origin-Opener-Policy','same-origin-allow-popups');
    headers.set('Cache-Control',/\/(main|chunk|styles)-[\w-]+\.(js|css)$/.test(path)?'public, max-age=31536000, immutable':'no-store');
    return new Response(upstream.body,{status:upstream.status,headers});
  }
};
