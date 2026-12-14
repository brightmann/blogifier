const h = x => String(x ?? '').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const https = s => { try {const u=new URL(s);return u.protocol==='https:' && !u.username && !u.password ? u.href : ''} catch {return ''} };
const digest = async value => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(value))), b=>b.toString(16).padStart(2,'0')).join('');
const equal = (a,b) => {if(a.length!==b.length)return false;let diff=0;for(let i=0;i<a.length;i++)diff|=a.charCodeAt(i)^b.charCodeAt(i);return diff===0};
const css=`*{box-sizing:border-box}body{margin:0;background:#fff;color:#172029;font:17px/1.62 system-ui,sans-serif}header,footer,main{max-width:760px;margin:auto;padding:20px 24px}header{display:flex;justify-content:space-between;align-items:center;border-bottom:1px solid #dce3e6}header a{font-weight:650}a{color:#145366}main{min-height:67vh;padding-top:34px}h1{font-size:clamp(2rem,6vw,3.2rem);line-height:1.09;margin:.3em 0 .6em}h2{line-height:1.25}h2 a{text-decoration:none}h2 a:hover{text-decoration:underline}.quiet,footer,time{color:#596771}small{display:block}article{border-bottom:1px solid #dce3e6;padding:12px 0 24px}figure{margin:18px 0}img{max-width:100%;height:auto;border-radius:5px}figure img{display:block}.cover{max-height:420px;object-fit:cover;width:100%}label{display:block;font-weight:600;margin-top:16px}input,textarea{display:block;width:100%;font:inherit;border:1px solid #8b9ba4;border-radius:5px;padding:9px 11px;color:inherit;background:white}textarea{min-height:270px}button,.btn{font:inherit;border:1px solid #145366;border-radius:5px;background:#145366;color:white;padding:8px 14px;cursor:pointer;text-decoration:none;display:inline-block;margin:10px 8px 0 0}nav{margin:23px 0}footer{border-top:1px solid #dce3e6}.error{color:#962528}.tag{font-weight:600;color:#495e66}.video iframe{display:block;width:100%;aspect-ratio:16/9;height:auto;border:0;border-radius:5px}`;
const headers={'Content-Type':'text/html; charset=utf-8','Content-Security-Policy':"default-src 'none'; style-src 'unsafe-inline'; img-src https:; frame-src https://youtube.com https://*.youtube.com https://youtube-nocookie.com https://*.youtube-nocookie.com https://youku.com https://*.youku.com https://videa.hu https://*.videa.hu; form-action 'self'; base-uri 'none'; frame-ancestors 'none'",'X-Content-Type-Options':'nosniff','Referrer-Policy':'same-origin','Cache-Control':'no-store'};
const page=(title,html,status=200)=>new Response(`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>${h(title)} | Blogifier Lite</title><style>${css}</style><header><a href="/">Blogifier Lite</a><a href="/admin">Admin</a></header><main>${html}</main><footer>Blogifier Lite</footer></html>`,{status,headers});
const missing=()=>page('Not found','<h1>Not found</h1><p><a href="/">Back to posts</a></p>',404);
const redirect=(path,cookie)=>new Response(null,{status:303,headers:{Location:path,'Cache-Control':'no-store',...(cookie?{'Set-Cookie':cookie}:{})}});
const cookie = (s, age) => `__Host-blogifier=${s}; Path=/; Secure; HttpOnly; SameSite=Strict; Max-Age=${age}`;
const stamp=s=>`<time datetime="${h(s)}">${h(String(s).slice(0,10))}</time>`;
const IFRAME_HOSTS=['youtube.com','youtube-nocookie.com','youku.com','videa.hu'];
const videoSrc = block => {
 const m=block.trim().match(/^<iframe\s[^>]*?src\s*=\s*["']([^"']+)["'][\s\S]*?>(?:\s*<\/iframe\s*>)?$/i);
 if(!m)return '';
 const u=https(m[1]); if(!u)return '';
 const host=new URL(u).hostname.toLowerCase();
 return IFRAME_HOSTS.some(d=>host===d||host.endsWith('.'+d))?u:'';
};
const md = x => x.replace(/\*\*([^*]+)\*\*/g,'<strong>$1</strong>');
const render = text => String(text).trim().split(/\r?\n\s*\r?\n/).map(block=>{
 const vid=videoSrc(block);
 if(vid)return `<figure class="video"><iframe src="${h(vid)}" title="Embedded video" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen loading="lazy" referrerpolicy="strict-origin-when-cross-origin"></iframe></figure>`;
 const img=block.trim().match(/^!\[([^\]]*)\]\(([^\s)]+)\)$/);
 if(img && https(img[2]))return `<figure><img src="${h(https(img[2]))}" alt="${h(img[1])}" loading="lazy">${img[1]?`<figcaption>${h(img[1])}</figcaption>`:''}</figure>`;
 return `<p>${md(h(block)).replace(/\r?\n/g,'<br>')}</p>`;
}).join('');
const slugFor = name => name.normalize('NFKC').toLowerCase().replace(/[^\p{L}\p{N}]+/gu,'-').replace(/^-+|-+$/g,'').slice(0,70).replace(/-+$/,'')||'post';
function editor(post={},err='') {return page(post.id?'Edit post':'New post',`<a href="/admin">Back to admin</a><h1>${post.id?'Edit post':'New post'}</h1>${err?`<p class="error" role="alert">${h(err)}</p>`:''}<form method="post" action="/admin/save"><input type="hidden" name="id" value="${h(post.id)}"><label for="title">Title</label><input id="title" name="title" maxlength="180" required value="${h(post.title)}"><label for="cover">Cover image URL (optional)</label><input id="cover" name="cover" type="url" maxlength="2048" placeholder="https://…" value="${h(post.cover)}"><label for="body">Post</label><small class="quiet">Plain text. Use **text** for bold. To add an image, put ![caption](https://…) on its own paragraph. To add a video, paste its YouTube, Youku or Videa iframe code on its own paragraph. Uploads are off.</small><textarea id="body" name="body" maxlength="100000" required>${h(post.body)}</textarea><button name="action" value="draft">Save as draft</button><button name="action" value="publish">Publish</button></form>${post.id?`<form method="post" action="/admin/delete"><input type="hidden" name="id" value="${h(post.id)}"><label><input type="checkbox" name="confirm" value="yes" required style="width:auto;display:inline"> Confirm permanent deletion</label><button>Delete post</button></form>`:''}`,err?400:200);}
export default {async fetch(request,env){
 try {
  const url=new URL(request.url),p=url.pathname,m=request.method,db=env.DB;
  if(!db)return page('Unavailable','<h1>Blog temporarily unavailable</h1>',503);
  if(m==='POST' && request.headers.get('Origin')!==url.origin && !(
    !request.headers.get('Origin') && request.headers.get('Sec-Fetch-Site')==='same-origin'))return page('Request denied','<h1>Request denied</h1>',403);
  if(m==='POST' && +(request.headers.get('Content-Length')||0)>1100000)return page('Too large','<h1>Post too large</h1>',413);
  if(p.startsWith('/admin')){
   if(!env.ADMIN_PASSWORD || env.ADMIN_PASSWORD.length<20)return page('Admin unavailable','<h1>Admin is not configured</h1>',503);
   const now=Math.floor(Date.now()/1000), active=(request.headers.get('Cookie')||'').match(/(?:^|;\s*)__Host-blogifier=([0-9]+)\.([0-9a-f]{64})(?:;|$)/);
   const sign = async exp => {
    const enc=new TextEncoder(),key=await crypto.subtle.importKey('raw',enc.encode(env.ADMIN_PASSWORD),{name:'HMAC',hash:'SHA-256'},false,['sign']);
    return Array.from(new Uint8Array(await crypto.subtle.sign('HMAC',key,enc.encode(`blogifier-session-v1:${url.origin}:${exp}`))),b=>b.toString(16).padStart(2,'0')).join('');
   };
   const authed=!!active && +active[1]>now && +active[1]<=now+28800 && equal(active[2],await sign(active[1]));
   if(m==='POST' && p==='/admin/login'){
    const data=new URLSearchParams((await request.text()).slice(0,2048));
    const password=data.get('password')||'';
    if(!equal(await digest(password),await digest(env.ADMIN_PASSWORD)))return page('Sign in','<h1>Sign in failed</h1><p><a href="/admin">Try again</a></p>',401);
    const exp=now+28800;
    return redirect('/admin',cookie(`${exp}.${await sign(exp)}`,28800));
   }
   if(!authed)return m==='GET'?page('Admin sign in','<h1>Admin sign in</h1><form method="post" action="/admin/login"><label for="password">Password</label><input id="password" name="password" type="password" maxlength="128" autocomplete="current-password" required><button>Sign in</button></form>'):page('Sign in required','<h1>Sign in required</h1>',401);
   if(m==='POST' && p==='/admin/logout')return redirect('/',cookie('',0));
   if(m==='GET' && p==='/admin'){
    const {results}=await db.prepare('SELECT id,title,slug,published_at FROM posts ORDER BY id DESC LIMIT 100').all();
    return page('Admin',`<h1>Posts</h1><a class="btn" href="/admin/edit">New post</a><form method="post" action="/admin/logout"><button>Sign out</button></form>${results.map(x=>`<article><a href="/admin/edit?id=${x.id}">${h(x.title)}</a> <span class="tag">${x.published_at?'Published':'Draft'}</span>${x.published_at?` · <a href="/post/${encodeURIComponent(x.slug)}">View</a>`:''}</article>`).join('') || '<p>No posts yet.</p>'}`);
   }
   if(m==='GET' && p==='/admin/edit'){
    const id=url.searchParams.get('id'); if(!id)return editor();
    const row=await db.prepare('SELECT id,title,cover,body FROM posts WHERE id=?').bind(id).first();return row?editor(row):missing();
   }
   if(m==='POST' && (p==='/admin/save'||p==='/admin/delete')){
    const raw=await request.text(); if(raw.length>1100000)return page('Too large','<h1>Post too large</h1>',413);
    const d=new URLSearchParams(raw),id=d.get('id')||'';
    if(p.endsWith('/delete')){if(!/^\d+$/.test(id)||d.get('confirm')!=='yes')return missing();await db.prepare('DELETE FROM posts WHERE id=?').bind(id).run();return redirect('/admin');}
    const title=(d.get('title')||'').trim(),body=(d.get('body')||'').trim(),cover=(d.get('cover')||'').trim(), published=d.get('action')==='publish'?new Date().toISOString():null;
    if(!title||!body||title.length>180||body.length>100000||cover.length>2048||(cover&&!https(cover)))return editor({id,title,body,cover},'Add a title and post, and use an HTTPS cover URL.');
    if(id){if(!/^\d+$/.test(id))return missing();await db.prepare('UPDATE posts SET title=?,body=?,cover=?,published_at=CASE WHEN ? IS NULL THEN NULL ELSE COALESCE(published_at,?) END WHERE id=?').bind(title,body,https(cover),published,published,id).run();}
    else {const slug=`${slugFor(title)}-${crypto.randomUUID().slice(0,8)}`;await db.prepare('INSERT INTO posts (title,slug,body,cover,published_at) VALUES (?,?,?,?,?)').bind(title,slug,body,https(cover),published).run();}
    return redirect('/admin');
   }
   return missing();
  }
  if(m!=='GET')return page('Method not allowed','<h1>Method not allowed</h1>',405);
  if(p==='/'){
   const n=Math.min(10000,Math.max(1,parseInt(url.searchParams.get('page'),10)||1));
   const {results}=await db.prepare('SELECT title,slug,cover,published_at,substr(body,1,180) AS excerpt FROM posts WHERE published_at IS NOT NULL ORDER BY published_at DESC,id DESC LIMIT 6 OFFSET ?').bind((n-1)*5).all();
   return page('Posts',`<h1>Posts</h1>${results.slice(0,5).map(x=>`<article><h2><a href="/post/${encodeURIComponent(x.slug)}">${h(x.title)}</a></h2>${stamp(x.published_at)}${x.cover?`<figure><img class="cover" src="${h(x.cover)}" alt="" loading="lazy"></figure>`:''}<p>${md(h(x.excerpt))}</p></article>`).join('')||'<p class="quiet">No posts published yet.</p>'}<nav>${n>1?`<a href="/?page=${n-1}">Newer posts</a> `:''}${results.length>5?`<a href="/?page=${n+1}">Older posts</a>`:''}</nav>`);
  }
  if(p.startsWith('/post/')){let slug;try{slug=decodeURIComponent(p.slice(6))}catch{return missing()};if(!slug||slug.length>100)return missing();const x=await db.prepare('SELECT title,body,cover,published_at FROM posts WHERE slug=? AND published_at IS NOT NULL').bind(slug).first();if(!x)return missing();return page(x.title,`<p><a href="/">All posts</a></p><h1>${h(x.title)}</h1>${stamp(x.published_at)}${x.cover?`<figure><img class="cover" src="${h(x.cover)}" alt=""></figure>`:''}${render(x.body)}`);}
  return missing();
 }catch {return page('Unavailable','<h1>Blog temporarily unavailable</h1><p>Try again later.</p>',503);}
}};
