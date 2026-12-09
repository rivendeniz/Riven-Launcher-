// Riven yerel cekirdek: hash, PNG/skin isleme, surec yonetimi, dizin boyutu.
// C# tarafindan P/Invoke ile cagrilir (extern "C", UTF-8 dizeler).
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <cstdlib>
#include <cmath>
#include <string>
#include <vector>
#include <algorithm>
#include <filesystem>
#include <zlib.h>
#ifdef _WIN32
  #define WIN32_LEAN_AND_MEAN
  #define NOMINMAX
  #include <windows.h>
  #define API extern "C" __declspec(dllexport)
#else
  #include <unistd.h>
  #include <sys/wait.h>
  #include <signal.h>
  #define API extern "C" __attribute__((visibility("default")))
#endif
namespace fs = std::filesystem;

// ---------------------------------------------------------------- SHA-1
struct Sha1 {
    uint32_t h[5] = {0x67452301, 0xEFCDAB89, 0x98BADCFE, 0x10325476, 0xC3D2E1F0};
    uint8_t buf[64]; uint64_t len = 0; size_t n = 0;
    static uint32_t rol(uint32_t v, int s) { return (v << s) | (v >> (32 - s)); }
    void block(const uint8_t* p) {
        uint32_t w[80];
        for (int i = 0; i < 16; i++) w[i] = (uint32_t)p[i*4] << 24 | p[i*4+1] << 16 | p[i*4+2] << 8 | p[i*4+3];
        for (int i = 16; i < 80; i++) w[i] = rol(w[i-3] ^ w[i-8] ^ w[i-14] ^ w[i-16], 1);
        uint32_t a = h[0], b = h[1], c = h[2], d = h[3], e = h[4];
        for (int i = 0; i < 80; i++) {
            uint32_t f, k;
            if (i < 20) { f = (b & c) | (~b & d); k = 0x5A827999; }
            else if (i < 40) { f = b ^ c ^ d; k = 0x6ED9EBA1; }
            else if (i < 60) { f = (b & c) | (b & d) | (c & d); k = 0x8F1BBCDC; }
            else { f = b ^ c ^ d; k = 0xCA62C1D6; }
            uint32_t t = rol(a, 5) + f + e + k + w[i];
            e = d; d = c; c = rol(b, 30); b = a; a = t;
        }
        h[0] += a; h[1] += b; h[2] += c; h[3] += d; h[4] += e;
    }
    void update(const uint8_t* p, size_t l) {
        len += l;
        while (l) { size_t t = std::min(l, 64 - n); memcpy(buf + n, p, t); n += t; p += t; l -= t;
            if (n == 64) { block(buf); n = 0; } }
    }
    std::string hex() {
        uint64_t bits = len * 8; uint8_t pad = 0x80; update(&pad, 1); pad = 0;
        while (n != 56) update(&pad, 1);
        uint8_t lb[8]; for (int i = 0; i < 8; i++) lb[i] = (uint8_t)(bits >> (56 - 8*i));
        update(lb, 8);
        char out[41]; for (int i = 0; i < 5; i++) snprintf(out + i*8, 9, "%08x", h[i]);
        return out;
    }
};

static void md5(const uint8_t* msg, size_t len, uint8_t out[16]) {
    static uint32_t K[64]; static bool init = false;
    if (!init) { for (int i = 0; i < 64; i++) K[i] = (uint32_t)(4294967296.0 * fabs(sin(i + 1.0))); init = true; }
    static const int S[64] = {7,12,17,22,7,12,17,22,7,12,17,22,7,12,17,22,5,9,14,20,5,9,14,20,5,9,14,20,5,9,14,20,
                              4,11,16,23,4,11,16,23,4,11,16,23,4,11,16,23,6,10,15,21,6,10,15,21,6,10,15,21,6,10,15,21};
    uint32_t a0 = 0x67452301, b0 = 0xefcdab89, c0 = 0x98badcfe, d0 = 0x10325476;
    std::vector<uint8_t> m(msg, msg + len); m.push_back(0x80);
    while (m.size() % 64 != 56) m.push_back(0);
    uint64_t bits = (uint64_t)len * 8; for (int i = 0; i < 8; i++) m.push_back((uint8_t)(bits >> (8*i)));
    for (size_t o = 0; o < m.size(); o += 64) {
        uint32_t M[16]; for (int i = 0; i < 16; i++) M[i] = m[o+i*4] | m[o+i*4+1] << 8 | m[o+i*4+2] << 16 | (uint32_t)m[o+i*4+3] << 24;
        uint32_t A = a0, B = b0, C = c0, D = d0;
        for (int i = 0; i < 64; i++) {
            uint32_t F; int g;
            if (i < 16) { F = (B & C) | (~B & D); g = i; }
            else if (i < 32) { F = (D & B) | (~D & C); g = (5*i + 1) % 16; }
            else if (i < 48) { F = B ^ C ^ D; g = (3*i + 5) % 16; }
            else { F = C ^ (B | ~D); g = (7*i) % 16; }
            F = F + A + K[i] + M[g]; A = D; D = C; C = B; B = B + ((F << S[i]) | (F >> (32 - S[i])));
        }
        a0 += A; b0 += B; c0 += C; d0 += D;
    }
    uint32_t r[4] = {a0, b0, c0, d0};
    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) out[i*4+j] = (uint8_t)(r[i] >> (8*j));
}

static int copy_out(const std::string& s, char* buf, int cap) {
    if (!buf || cap <= 0) return (int)s.size();
    int n = (int)std::min<size_t>(s.size(), cap - 1); memcpy(buf, s.data(), n); buf[n] = 0; return (int)s.size();
}

API int riven_sha1_file(const char* path, char* out, int cap) {
#ifdef _WIN32
    int wn = MultiByteToWideChar(CP_UTF8, 0, path, -1, 0, 0); if (wn <= 0) return -1;
    std::wstring wp(wn, 0); MultiByteToWideChar(CP_UTF8, 0, path, -1, &wp[0], wn);
    FILE* f = _wfopen(wp.c_str(), L"rb");
#else
    FILE* f = fopen(path, "rb");
#endif
    if (!f) return -1;
    Sha1 s; std::vector<uint8_t> b(1 << 20); size_t n;
    while ((n = fread(b.data(), 1, b.size(), f)) > 0) s.update(b.data(), n);
    fclose(f); return copy_out(s.hex(), out, cap);
}

// Cevrimdisi UUID: MD5("OfflinePlayer:" + ad), surum 3 / RFC4122 varyanti (Python uuid.UUID(version=3) ile ayni).
API int riven_offline_uuid(const char* name, char* out, int cap) {
    std::string m = std::string("OfflinePlayer:") + name; uint8_t d[16];
    md5((const uint8_t*)m.data(), m.size(), d); d[6] = (d[6] & 0x0f) | 0x30; d[8] = (d[8] & 0x3f) | 0x80;
    char t[37]; snprintf(t, sizeof t, "%02x%02x%02x%02x-%02x%02x-%02x%02x-%02x%02x-%02x%02x%02x%02x%02x%02x",
        d[0],d[1],d[2],d[3],d[4],d[5],d[6],d[7],d[8],d[9],d[10],d[11],d[12],d[13],d[14],d[15]);
    return copy_out(t, out, cap);
}

// ---------------------------------------------------------------- PNG
struct Img { int w = 0, h = 0; std::vector<uint8_t> px; };   // RGBA

static bool png_decode(const uint8_t* d, size_t n, Img& im) {
    static const uint8_t sig[8] = {0x89,'P','N','G',13,10,0x1a,10};
    if (n < 33 || memcmp(d, sig, 8)) return false;
    size_t p = 8; int bd = 0, ct = 0, il = 0; std::vector<uint8_t> idat, plte, trns;
    while (p + 12 <= n) {
        uint32_t l = d[p] << 24 | d[p+1] << 16 | d[p+2] << 8 | d[p+3]; const uint8_t* t = d + p + 4; const uint8_t* b = d + p + 8;
        if (p + 12 + (size_t)l > n) return false;
        if (!memcmp(t, "IHDR", 4)) { im.w = b[0]<<24|b[1]<<16|b[2]<<8|b[3]; im.h = b[4]<<24|b[5]<<16|b[6]<<8|b[7]; bd = b[8]; ct = b[9]; il = b[12]; }
        else if (!memcmp(t, "PLTE", 4)) plte.assign(b, b + l);
        else if (!memcmp(t, "tRNS", 4)) trns.assign(b, b + l);
        else if (!memcmp(t, "IDAT", 4)) idat.insert(idat.end(), b, b + l);
        else if (!memcmp(t, "IEND", 4)) break;
        p += 12 + l;
    }
    if (il || bd != 8 || im.w <= 0 || im.h <= 0 || im.w > 4096 || im.h > 4096) return false;
    int ch = ct == 6 ? 4 : ct == 2 ? 3 : ct == 0 ? 1 : ct == 4 ? 2 : ct == 3 ? 1 : 0; if (!ch) return false;
    size_t stride = (size_t)im.w * ch, raw = (stride + 1) * im.h; std::vector<uint8_t> z(raw); uLongf zl = (uLongf)raw;
    if (uncompress(z.data(), &zl, idat.data(), (uLong)idat.size()) != Z_OK || zl != raw) return false;
    std::vector<uint8_t> out(stride * im.h);
    for (int y = 0; y < im.h; y++) {
        int f = z[y * (stride + 1)]; const uint8_t* s = &z[y * (stride + 1) + 1]; uint8_t* c = &out[y * stride]; const uint8_t* u = y ? c - stride : nullptr;
        for (size_t x = 0; x < stride; x++) {
            int a = x >= (size_t)ch ? c[x - ch] : 0, b = u ? u[x] : 0, cc = (u && x >= (size_t)ch) ? u[x - ch] : 0, v = s[x];
            switch (f) { case 1: v += a; break; case 2: v += b; break; case 3: v += (a + b) / 2; break;
                case 4: { int pp = a + b - cc, pa = abs(pp - a), pb = abs(pp - b), pc = abs(pp - cc); v += (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : cc); break; } }
            c[x] = (uint8_t)v;
        }
    }
    im.px.assign((size_t)im.w * im.h * 4, 255);
    for (int i = 0; i < im.w * im.h; i++) { const uint8_t* s = &out[i * ch]; uint8_t* q = &im.px[i * 4];
        switch (ct) { case 6: memcpy(q, s, 4); break; case 2: q[0]=s[0]; q[1]=s[1]; q[2]=s[2]; break;
            case 0: q[0]=q[1]=q[2]=s[0]; break; case 4: q[0]=q[1]=q[2]=s[0]; q[3]=s[1]; break;
            case 3: { int k = s[0]; if (k*3+2 < (int)plte.size()) { q[0]=plte[k*3]; q[1]=plte[k*3+1]; q[2]=plte[k*3+2]; } if (k < (int)trns.size()) q[3]=trns[k]; break; } } }
    return true;
}

static void put32(std::vector<uint8_t>& v, uint32_t x) { for (int i = 3; i >= 0; i--) v.push_back((uint8_t)(x >> (8*i))); }
static void chunk(std::vector<uint8_t>& o, const char* t, const std::vector<uint8_t>& b) {
    put32(o, (uint32_t)b.size()); size_t s = o.size(); o.insert(o.end(), t, t + 4); o.insert(o.end(), b.begin(), b.end());
    put32(o, (uint32_t)crc32(0, o.data() + s, (uInt)(o.size() - s)));
}
static std::vector<uint8_t> png_encode(const Img& im) {
    std::vector<uint8_t> o = {0x89,'P','N','G',13,10,0x1a,10}, hd, raw;
    put32(hd, im.w); put32(hd, im.h); hd.insert(hd.end(), {8, 6, 0, 0, 0}); chunk(o, "IHDR", hd);
    for (int y = 0; y < im.h; y++) { raw.push_back(0); raw.insert(raw.end(), im.px.begin() + (size_t)y * im.w * 4, im.px.begin() + (size_t)(y + 1) * im.w * 4); }
    uLongf cl = compressBound((uLong)raw.size()); std::vector<uint8_t> z(cl); compress2(z.data(), &cl, raw.data(), (uLong)raw.size(), 6); z.resize(cl);
    chunk(o, "IDAT", z); chunk(o, "IEND", {}); return o;
}

// 64x32 eski skin'i 64x64'e cevirir (sol kol/bacak sagdan aynalanir). Donus: bayt; hata -1; kucuk tampon -(gereken).
API int riven_skin_to_64(const uint8_t* in, int n, uint8_t* out, int cap) {
    Img im; if (!png_decode(in, n, im) || im.w != 64 || (im.h != 64 && im.h != 32)) return -1;
    Img r; r.w = r.h = 64; r.px.assign(64 * 64 * 4, 0); memcpy(r.px.data(), im.px.data(), im.px.size());
    if (im.h == 32) {
        auto px = [&](int x, int y) { return &r.px[((size_t)y * 64 + x) * 4]; };
        auto mir = [&](int sx, int sy, int w, int h, int dx, int dy) {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) memcpy(px(dx + x, dy + y), px(sx + (w - 1 - x), sy + y), 4); };
        auto limb = [&](int ox, int oy, int dx, int dy) {
            mir(ox + 4, oy, 4, 4, dx + 4, dy); mir(ox + 8, oy, 4, 4, dx + 8, dy);
            mir(ox, oy + 4, 4, 12, dx + 8, dy + 4); mir(ox + 4, oy + 4, 4, 12, dx + 4, dy + 4);
            mir(ox + 8, oy + 4, 4, 12, dx, dy + 4); mir(ox + 12, oy + 4, 4, 12, dx + 12, dy + 4); };
        limb(0, 16, 16, 48); limb(40, 16, 32, 48);
    }
    auto o = png_encode(r); if ((int)o.size() > cap) return -(int)o.size(); memcpy(out, o.data(), o.size()); return (int)o.size();
}

API int riven_png_alpha(const uint8_t* in, int n, int x, int y) {
    Img im; if (!png_decode(in, n, im) || x < 0 || y < 0 || x >= im.w || y >= im.h) return -1; return im.px[((size_t)y * im.w + x) * 4 + 3];
}
// Slim (Alex, 3 piksel kol) mi? 64x64'te kol on yuzunun sag sutunu seffafsa slim.
API int riven_skin_is_slim(const uint8_t* in, int n) {
    Img im; if (!png_decode(in, n, im) || im.w != 64 || im.h != 64) return 0;
    return (im.px[((size_t)20 * 64 + 54) * 4 + 3] == 0 && im.px[((size_t)30 * 64 + 54) * 4 + 3] == 0) ? 1 : 0;
}
API int riven_png_size(const uint8_t* in, int n, int* w, int* h) { Img im; if (!png_decode(in, n, im)) return 0; *w = im.w; *h = im.h; return 1; }

// ---------------------------------------------------------------- dizin
API int64_t riven_dir_size(const char* path) {
    int64_t t = 0; std::error_code ec;
    for (fs::recursive_directory_iterator it(fs::u8path(path), fs::directory_options::skip_permission_denied, ec), e; !ec && it != e; it.increment(ec))
        if (it->is_regular_file(ec)) t += (int64_t)it->file_size(ec);
    return t;
}

// ---------------------------------------------------------------- surec
typedef void (*LineCb)(const char*);

// argv: null sonlu UTF-8 dizi. Her cikti satirinda cb cagrilir. Donus: cikis kodu (baslatilamazsa -1).
API int riven_run(const char** argv, const char* cwd, LineCb cb, int64_t* pid_out) {
#ifdef _WIN32
    auto wide = [](const char* s) { int n = MultiByteToWideChar(CP_UTF8, 0, s, -1, 0, 0); std::wstring w(n, 0); MultiByteToWideChar(CP_UTF8, 0, s, -1, &w[0], n); w.resize(n - 1); return w; };
    std::wstring cmd;
    for (int i = 0; argv[i]; i++) { std::wstring a = wide(argv[i]), q = L"\""; size_t bs = 0;
        for (size_t k = 0; k <= a.size(); k++) {
            if (k < a.size() && a[k] == L'\\') { bs++; continue; }
            if (k == a.size()) { q.append(bs * 2, L'\\'); break; }
            if (a[k] == L'"') { q.append(bs * 2 + 1, L'\\'); q += L'"'; } else { q.append(bs, L'\\'); q += a[k]; }
            bs = 0; }
        q += L'"'; if (i) cmd += L' '; cmd += q; }
    SECURITY_ATTRIBUTES sa{sizeof sa, 0, TRUE}; HANDLE rd, wr; if (!CreatePipe(&rd, &wr, &sa, 0)) return -1;
    SetHandleInformation(rd, HANDLE_FLAG_INHERIT, 0);
    STARTUPINFOW si{}; si.cb = sizeof si; si.dwFlags = STARTF_USESTDHANDLES; si.hStdOutput = si.hStdError = wr;
    PROCESS_INFORMATION pi{}; std::wstring wc = wide(cwd);
    if (!CreateProcessW(0, &cmd[0], 0, 0, TRUE, CREATE_NO_WINDOW, 0, wc.c_str(), &si, &pi)) { CloseHandle(rd); CloseHandle(wr); return -1; }
    CloseHandle(wr); if (pid_out) *pid_out = pi.dwProcessId;
    std::string acc; char b[4096]; DWORD n;
    while (ReadFile(rd, b, sizeof b, &n, 0) && n) { acc.append(b, n); size_t p;
        while ((p = acc.find('\n')) != std::string::npos) { std::string l = acc.substr(0, p); if (!l.empty() && l.back() == '\r') l.pop_back(); if (cb) cb(l.c_str()); acc.erase(0, p + 1); } }
    if (!acc.empty() && cb) cb(acc.c_str());
    WaitForSingleObject(pi.hProcess, INFINITE); DWORD code = 0; GetExitCodeProcess(pi.hProcess, &code);
    CloseHandle(pi.hProcess); CloseHandle(pi.hThread); CloseHandle(rd); return (int)code;
#else
    int fd[2]; if (pipe(fd)) return -1;
    pid_t pid = fork(); if (pid < 0) return -1;
    if (pid == 0) { setpgid(0, 0); dup2(fd[1], 1); dup2(fd[1], 2); close(fd[0]); close(fd[1]);
        if (chdir(cwd)) _exit(127); execvp(argv[0], (char* const*)argv); _exit(127); }
    close(fd[1]); if (pid_out) *pid_out = pid;
    std::string acc; char b[4096]; ssize_t n;
    while ((n = read(fd[0], b, sizeof b)) > 0) { acc.append(b, n); size_t p;
        while ((p = acc.find('\n')) != std::string::npos) { if (cb) cb(acc.substr(0, p).c_str()); acc.erase(0, p + 1); } }
    if (!acc.empty() && cb) cb(acc.c_str());
    close(fd[0]); int st = 0; waitpid(pid, &st, 0); return WIFEXITED(st) ? WEXITSTATUS(st) : -1;
#endif
}

API void riven_kill(int64_t pid) {
#ifdef _WIN32
    HANDLE h = OpenProcess(PROCESS_TERMINATE, FALSE, (DWORD)pid); if (h) { TerminateProcess(h, 1); CloseHandle(h); }
#else
    kill(-(pid_t)pid, SIGTERM);
#endif
}
API int riven_version() { return 1; }
