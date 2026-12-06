"""Reference values for the distribution tests: closed forms only (Python math), cross-checked
against Python's own random generators so a wrong formula shows up before it reaches a C# test."""
import math, random

SQ2 = math.sqrt(2)
def Phi(z): return 0.5 * math.erfc(-z / SQ2)

# ---- incomplete gamma / beta (Numerical Recipes style) ----
def gammp(a, x):
    if x <= 0: return 0.0
    if x < a + 1:
        ap = a; s = d = 1.0 / a
        for _ in range(10000):
            ap += 1; d *= x / ap; s += d
            if abs(d) < abs(s) * 1e-16: break
        return s * math.exp(-x + a * math.log(x) - math.lgamma(a))
    b = x + 1 - a; c = 1e300; d = 1 / b; h = d
    for i in range(1, 10000):
        an = -i * (i - a); b += 2
        d = an * d + b; d = d if abs(d) > 1e-300 else 1e-300
        c = b + an / c; c = c if abs(c) > 1e-300 else 1e-300
        d = 1 / d; delta = d * c; h *= delta
        if abs(delta - 1) < 1e-16: break
    return 1 - math.exp(-x + a * math.log(x) - math.lgamma(a)) * h

def betacf(a, b, x):
    qab = a + b; qap = a + 1; qam = a - 1; c = 1.0; d = 1 - qab * x / qap
    d = 1 / (d if abs(d) > 1e-300 else 1e-300); h = d
    for m in range(1, 10000):
        m2 = 2 * m
        aa = m * (b - m) * x / ((qam + m2) * (a + m2))
        d = 1 + aa * d; d = 1 / (d if abs(d) > 1e-300 else 1e-300)
        c = 1 + aa / c; c = c if abs(c) > 1e-300 else 1e-300
        h *= d * c
        aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2))
        d = 1 + aa * d; d = 1 / (d if abs(d) > 1e-300 else 1e-300)
        c = 1 + aa / c; c = c if abs(c) > 1e-300 else 1e-300
        delta = d * c; h *= delta
        if abs(delta - 1) < 1e-16: break
    return h

def betai(a, b, x):
    if x <= 0: return 0.0
    if x >= 1: return 1.0
    bt = math.exp(math.lgamma(a + b) - math.lgamma(a) - math.lgamma(b) + a * math.log(x) + b * math.log1p(-x))
    if x < (a + 1) / (a + b + 2): return bt * betacf(a, b, x) / a
    return 1 - bt * betacf(b, a, 1 - x) / b

def simpson(f, lo, hi, n=4000):
    h = (hi - lo) / n
    s = f(lo) + f(hi)
    for i in range(1, n):
        s += (4 if i % 2 else 2) * f(lo + i * h)
    return s * h / 3

def normal_moments(g):
    phi = lambda z: math.exp(-z * z / 2) / math.sqrt(2 * math.pi)
    m1 = simpson(lambda z: g(z) * phi(z), -12, 12)
    m2 = simpson(lambda z: g(z) ** 2 * phi(z), -12, 12)
    return m1, m2 - m1 * m1

EULER = 0.5772156649015329
LN_SIG = 0.75

def lnms(m, s):
    s2 = LN_SIG ** 2
    beta = s / (math.exp(s2 / 2) * math.sqrt(math.exp(s2) - 1))
    return m - beta * math.exp(s2 / 2), beta

# ---- families: (mean, variance, cdf, sampler) ----
def fam(name, p):
    if name == 'gamma':
        g, b, a = p
        return g + a * b, a * b * b, lambda x: gammp(a, (x - g) / b), lambda r: g + b * r.gammavariate(a, 1)
    if name == 'erlang':
        g, b, m = p
        return g + m * b, m * b * b, lambda x: gammp(m, (x - g) / b), lambda r: g + b * r.gammavariate(m, 1)
    if name == 'weibull':
        g, b, a = p
        m = g + b * math.gamma(1 + 1 / a)
        v = b * b * (math.gamma(1 + 2 / a) - math.gamma(1 + 1 / a) ** 2)
        return m, v, lambda x: 1 - math.exp(-((x - g) / b) ** a), lambda r: g + r.weibullvariate(b, a)
    if name == 'lognormal':
        g, mu, s = p
        return (g + math.exp(mu + s * s / 2), math.exp(2 * mu + s * s) * (math.exp(s * s) - 1),
                lambda x: Phi((math.log(x - g) - mu) / s), lambda r: g + r.lognormvariate(mu, s))
    if name == 'lognormal2':
        g, b, s = p
        return fam('lognormal', (g, math.log(b), s))
    if name == 'lognormalmeanstddev':
        m, s = p
        g, b = lnms(m, s)
        return fam('lognormal2', (g, b, LN_SIG))
    if name == 'loglogistic':
        g, b, a = p
        t = math.pi / a
        m = g + b * t / math.sin(t)
        v = b * b * (2 * t / math.sin(2 * t) - t * t / math.sin(t) ** 2)
        def smp(r):
            u = r.random()
            while u == 0: u = r.random()
            return g + b * (u / (1 - u)) ** (1 / a)
        return m, v, lambda x: 1 / (1 + ((x - g) / b) ** (-a)), smp
    if name == 'loglaplace':
        g, b, a = p
        m = g + b * a * a / (a * a - 1)
        v = b * b * a * a * (2 * a * a + 1) / ((a * a - 1) ** 2 * (a * a - 4))
        def cdf(x):
            y = (x - g) / b
            return 0.5 * y ** a if y <= 1 else 1 - 0.5 * y ** (-a)
        def smp(r):
            # independent route: log of the ratio is Laplace(0, 1/a)
            e = r.expovariate(a) * (1 if r.random() < 0.5 else -1)
            return g + b * math.exp(e)
        return m, v, cdf, smp
    if name == 'inversegaussian':
        g, mu, lam = p
        def cdf(x):
            y = x - g
            k = math.sqrt(lam / y)
            return Phi(k * (y / mu - 1)) + math.exp(2 * lam / mu) * Phi(-k * (y / mu + 1))
        def smp(r):
            # Wald from a Brownian first passage would be slow; use the standard textbook transform
            n = r.gauss(0, 1); y = n * n
            x = mu + mu * mu * y / (2 * lam) - mu / (2 * lam) * math.sqrt(4 * mu * lam * y + mu * mu * y * y)
            return g + (x if r.random() <= mu / (mu + x) else mu * mu / x)
        return g + mu, mu ** 3 / lam, cdf, smp
    if name == 'pearsont5':
        g, b, a = p
        return (g + b / (a - 1), b * b / ((a - 1) ** 2 * (a - 2)),
                lambda x: 1 - gammp(a, b / (x - g)), lambda r: g + b / r.gammavariate(a, 1))
    if name == 'pearsont6':
        g, b, a1, a2 = p
        m = g + b * a1 / (a2 - 1)
        v = b * b * a1 * (a1 + a2 - 1) / ((a2 - 2) * (a2 - 1) ** 2)
        def cdf(x):
            y = (x - g) / b
            return betai(a1, a2, y / (1 + y))
        return m, v, cdf, lambda r: g + b * r.gammavariate(a1, 1) / r.gammavariate(a2, 1)
    if name == 'invertedweibull':
        g, b, a = p
        m = g + b * math.gamma(1 - 1 / a)
        v = b * b * (math.gamma(1 - 2 / a) - math.gamma(1 - 1 / a) ** 2)
        return m, v, lambda x: math.exp(-(b / (x - g)) ** a), lambda r: g + 1 / r.weibullvariate(1 / b, a)
    if name == 'pareto':
        c, a = p
        return (c * a / (a - 1), c * c * a / ((a - 1) ** 2 * (a - 2)),
                lambda x: 1 - (c / x) ** a, lambda r: c * r.paretovariate(a))
    if name == 'johnsonbounded':
        lo, hi, a1, a2 = p
        g = lambda z: lo + (hi - lo) / (1 + math.exp(-(z - a1) / a2))
        m, v = normal_moments(g)
        return m, v, lambda x: Phi(a1 + a2 * math.log((x - lo) / (hi - x))), lambda r: g(r.gauss(0, 1))
    if name == 'johnsonunbounded':
        g0, b, a1, a2 = p
        w = math.exp(1 / (a2 * a2))
        m = g0 - b * math.sqrt(w) * math.sinh(a1 / a2)
        v = b * b / 2 * (w - 1) * (w * math.cosh(2 * a1 / a2) + 1)
        return (m, v, lambda x: Phi(a1 + a2 * math.asinh((x - g0) / b)),
                lambda r: g0 + b * math.sinh((r.gauss(0, 1) - a1) / a2))
    if name == 'beta':
        lo, hi, a1, a2 = p
        s = a1 + a2
        return (lo + (hi - lo) * a1 / s, (hi - lo) ** 2 * a1 * a2 / (s * s * (s + 1)),
                lambda x: betai(a1, a2, (x - lo) / (hi - lo)), lambda r: lo + (hi - lo) * r.betavariate(a1, a2))
    if name == 'logistic':
        mu, s = p
        def smp(r):
            u = r.random()
            while u == 0: u = r.random()
            return mu + s * math.log(u / (1 - u))
        return mu, s * s * math.pi ** 2 / 3, lambda x: 1 / (1 + math.exp(-(x - mu) / s)), smp
    if name == 'laplace':
        mu, b = p
        def cdf(x):
            return 0.5 * math.exp((x - mu) / b) if x < mu else 1 - 0.5 * math.exp(-(x - mu) / b)
        return mu, 2 * b * b, cdf, lambda r: mu + r.expovariate(1 / b) * (1 if r.random() < 0.5 else -1)
    if name == 'cauchy':
        mu, s = p
        return (float('nan'), float('nan'), lambda x: 0.5 + math.atan((x - mu) / s) / math.pi,
                lambda r: mu + s * math.tan(math.pi * (r.random() - 0.5)))
    if name == 'extremevaluemax':
        mu, b = p
        return (mu + b * EULER, math.pi ** 2 * b * b / 6, lambda x: math.exp(-math.exp(-(x - mu) / b)),
                lambda r: mu - b * math.log(r.expovariate(1)))
    if name == 'extremevaluemin':
        mu, b = p
        return (mu - b * EULER, math.pi ** 2 * b * b / 6, lambda x: 1 - math.exp(-math.exp((x - mu) / b)),
                lambda r: mu + b * math.log(r.expovariate(1)))
    raise KeyError(name)

def truncated(cdf, x):
    f0 = cdf(0.0) if True else 0
    return (cdf(x) - f0) / (1 - f0)

# ---- discrete pmfs (direct formulas) ----
def dpmf(name, p):
    if name == 'poisson':
        lam, = p
        return lam, lam, lambda k: math.exp(k * math.log(lam) - lam - math.lgamma(k + 1))
    if name == 'binomial':
        t, pc = p; q = pc / 100
        return t * q, t * q * (1 - q), lambda k: math.comb(t, k) * q ** k * (1 - q) ** (t - k) if t < 2000 else \
            math.exp(math.lgamma(t + 1) - math.lgamma(k + 1) - math.lgamma(t - k + 1) + k * math.log(q) + (t - k) * math.log1p(-q))
    if name == 'bernoulli':
        pc, a, b = p; q = pc / 100
        return q * a + (1 - q) * b, q * (1 - q) * (a - b) ** 2, lambda k: (q if k == a else 0) + (1 - q if k == b else 0)
    if name == 'geometric':
        pc, = p; q = pc / 100
        return (1 - q) / q, (1 - q) / q ** 2, lambda k: q * (1 - q) ** k
    if name == 'negativebinomial':
        s, pc = p; q = pc / 100
        return s * (1 - q) / q, s * (1 - q) / q ** 2, lambda k: math.comb(k + s - 1, k) * q ** s * (1 - q) ** k
    if name == 'hypergeometric':
        t, m, n = p
        mean = t * m / n
        var = t * (m / n) * (1 - m / n) * (n - t) / (n - 1)
        return mean, var, lambda k: math.comb(m, k) * math.comb(n - m, t - k) / math.comb(n, t)
    if name == 'logarithmic':
        th, = p
        a = -1 / math.log1p(-th)
        return a * th / (1 - th), a * th * (1 - a * th) / (1 - th) ** 2, lambda k: a * th ** k / k
    if name == 'discreteuniform':
        lo, hi = p
        return (lo + hi) / 2, ((hi - lo + 1) ** 2 - 1) / 12, lambda k: 1 / (hi - lo + 1) if lo <= k <= hi else 0
    raise KeyError(name)

CONT = [
    ('Gamma', 'gamma', (2, 3, 4), (8, 13, 20)),
    ('Gamma', 'gamma', (0, 2, 0.5), (0.1, 0.5, 2)),
    ('Erlang', 'erlang', (1, 2, 3), (4, 6.5, 10)),
    ('Weibull', 'weibull', (1, 3, 1.5), (2, 3.5, 5.5)),
    ('Lognormal', 'lognormal', (1, 0.5, 0.4), (2.2, 2.65, 3.3)),
    ('Lognormal2', 'lognormal2', (0, 9.407, 0.4628), (6, 9.4, 14)),
    ('LognormalMeanStdDev', 'lognormalmeanstddev', (10, 4), (7, 9.5, 13)),
    ('LogLogistic', 'loglogistic', (0, 53.854, 10.428), (50, 54, 58)),
    ('LogLaplace', 'loglaplace', (0, 2, 6), (1.6, 2, 2.6)),
    ('InverseGaussian', 'inversegaussian', (1, 2, 8), (2.2, 2.9, 3.8)),
    ('PearsonT5', 'pearsont5', (0, 7, 8), (0.7, 0.95, 1.3)),
    ('PearsonT6', 'pearsont6', (0, 2, 3, 8), (0.4, 0.75, 1.2)),
    ('InvertedWeibull', 'invertedweibull', (0, 2, 6), (1.8, 2.1, 2.6)),
    ('Pareto', 'pareto', (2, 6), (2.08, 2.25, 2.6)),
    ('JohnsonBounded', 'johnsonbounded', (1, 5, 0.5, 1.2), (2, 2.8, 3.8)),
    ('JohnsonUnbounded', 'johnsonunbounded', (10, 2, -0.5, 2), (9.5, 10.6, 11.8)),
    ('Beta', 'beta', (1, 4, 2, 3), (1.7, 2.1, 2.7)),
    ('Logistic', 'logistic', (153.5, 10), (140, 153.5, 168)),
    ('Laplace', 'laplace', (10, 1), (9, 10, 11.2)),
    ('ExtremeValueMax', 'extremevaluemax', (10, 2), (9, 11, 13.5)),
    ('ExtremeValueMin', 'extremevaluemin', (20, 2), (16.5, 19, 21)),
]

DISC = [
    ('Poisson', 'poisson', (3.5,), (2, 3, 5)),
    ('Poisson', 'poisson', (1500,), (1480, 1500, 1550)),
    ('Binomial', 'binomial', (20, 30), (4, 6, 9)),
    ('Binomial', 'binomial', (100000, 40), (39900, 40000, 40150)),
    ('Bernoulli', 'bernoulli', (30, 5, 2), (5, 2, 3)),
    ('Geometric', 'geometric', (25,), (0, 1, 4)),
    ('NegativeBinomial', 'negativebinomial', (3, 40), (2, 4, 8)),
    ('Hypergeometric', 'hypergeometric', (10, 30, 100), (2, 3, 5)),
    ('Logarithmic', 'logarithmic', (0.7,), (1, 2, 5)),
    ('DiscreteUniform', 'discreteuniform', (2, 7), (2, 4, 7)),
]

def mc_check():
    r = random.Random(12345)
    n = 200000
    worst = 0
    for enum, name, p, xs in CONT:
        m, v, cdf, smp = fam(name, p)
        xsamp = [smp(r) for _ in range(n)]
        sm = sum(xsamp) / n
        sv = sum((x - sm) ** 2 for x in xsamp) / (n - 1)
        zm = (sm - m) / math.sqrt(v / n)
        zf = []
        for x in xs:
            F = cdf(x)
            fn = sum(1 for y in xsamp if y <= x) / n
            zf.append((fn - F) / math.sqrt(F * (1 - F) / n))
        worst = max([worst, abs(zm)] + [abs(z) for z in zf])
        print(f'{name:22s} zmean={zm:+.2f} varratio={sv / v:.4f} zcdf=' + ' '.join(f'{z:+.2f}' for z in zf))
    print('worst z', worst)

def emit():
    print('// continuous: family, parameters, mean, variance, (x, F(x)) x3')
    for enum, name, p, xs in CONT:
        m, v, cdf, _ = fam(name, p)
        pts = ', '.join(f'{x!r}, {cdf(x)!r}' for x in xs)
        print(f'{{ DistributionFamily.{enum}, [{", ".join(repr(float(t)) for t in p)}], {m!r}, {v!r}, [{pts}] }},')
    print('// discrete: family, parameters, mean, variance, (k, P(k)) x3')
    for enum, name, p, ks in DISC:
        m, v, pmf = dpmf(name, p)
        pts = ', '.join(f'{k!r}, {pmf(k)!r}' for k in ks)
        print(f'{{ DistributionFamily.{enum}, [{", ".join(repr(float(t)) for t in p)}], {m!r}, {v!r}, [{pts}] }},')
    # Cauchy truncated at zero by resampling
    _, _, cdf, _ = fam('cauchy', (5, 1))
    print('cauchy(5,1) truncated:', [(x, truncated(cdf, x)) for x in (3.0, 5.0, 8.0)], 'F0', cdf(0.0))
    _, _, cdf, _ = fam('logistic', (1, 2))
    print('logistic(1,2) truncated:', [(x, truncated(cdf, x)) for x in (0.5, 2.0, 5.0)], 'F0', cdf(0.0))
    _, _, cdf, _ = fam('logistic', (1, 2))
    # truncated logistic mean by integration of the survival function
    f0 = cdf(0.0)
    tm = simpson(lambda x: (1 - cdf(x)) / (1 - f0), 0, 200, 20000)
    print('logistic(1,2) truncated mean', tm)
    print('lnms(10,4) ->', lnms(10, 4))

if __name__ == '__main__':
    import sys
    if 'mc' in sys.argv: mc_check()
    else: emit()
