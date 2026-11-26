INSERT INTO portfolio.course (course_code, course_title, term_taken)
VALUES
    ('IT 301', 'Web Systems and Technologies', '1st Semester 2026-2027'),
    ('IT 302', 'Database Management Systems', '1st Semester 2026-2027'),
    ('NET 301', 'Enterprise Network Design', '2nd Semester 2025-2026')
ON CONFLICT (course_code) DO NOTHING;

INSERT INTO portfolio.project (course_id, title, summary, video_url, repo_url)
SELECT c.course_id,
       'ASP.NET Core MVC Portfolio App',
       'Portfolio management web application built with ASP.NET Core MVC and Npgsql against Supabase PostgreSQL.',
       'https://example.com/demo-portfolio',
       'https://github.com/UBSITAdrianCBernardez/portfolio'
FROM portfolio.course c
WHERE c.course_code = 'IT 301'
ON CONFLICT (course_id, title) DO NOTHING;

INSERT INTO portfolio.project (course_id, title, summary, video_url, repo_url)
SELECT c.course_id,
       'Supabase Relational Schema Lab',
       'Normalized PostgreSQL schema with foreign key, unique, and check constraints.',
       NULL,
       'https://github.com/UBSITAdrianCBernardez/library'
FROM portfolio.course c
WHERE c.course_code = 'IT 302'
ON CONFLICT (course_id, title) DO NOTHING;

INSERT INTO portfolio.project_image (project_id, image_url, caption)
SELECT p.project_id,
       'https://images.unsplash.com/photo-1555066931-4365d14bab8c',
       'MVC architecture and database integration view'
FROM portfolio.project p
JOIN portfolio.course c ON c.course_id = p.course_id
WHERE c.course_code = 'IT 301' AND p.title = 'ASP.NET Core MVC Portfolio App'
ON CONFLICT (project_id, image_url) DO NOTHING;