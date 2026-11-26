CREATE SCHEMA IF NOT EXISTS portfolio;

CREATE TABLE IF NOT EXISTS portfolio.course (
    course_id    BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    course_code  VARCHAR(30)  NOT NULL,
    course_title VARCHAR(150) NOT NULL,
    term_taken   VARCHAR(60)  NOT NULL,

    CONSTRAINT uq_portfolio_course_code UNIQUE (course_code),
    CONSTRAINT chk_portfolio_course_code_not_blank CHECK (btrim(course_code) <> ''),
    CONSTRAINT chk_portfolio_course_title_not_blank CHECK (btrim(course_title) <> ''),
    CONSTRAINT chk_portfolio_course_term_not_blank CHECK (btrim(term_taken) <> '')
);

CREATE TABLE IF NOT EXISTS portfolio.project (
    project_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    course_id  BIGINT       NOT NULL,
    title      VARCHAR(150) NOT NULL,
    summary    TEXT         NOT NULL,
    video_url  TEXT         NULL,
    repo_url   TEXT         NULL,

    CONSTRAINT fk_portfolio_project_course
        FOREIGN KEY (course_id)
        REFERENCES portfolio.course (course_id)
        ON DELETE RESTRICT,
    CONSTRAINT uq_portfolio_project_course_title UNIQUE (course_id, title),
    CONSTRAINT chk_portfolio_project_title_not_blank CHECK (btrim(title) <> ''),
    CONSTRAINT chk_portfolio_project_summary_not_blank CHECK (btrim(summary) <> ''),
    CONSTRAINT chk_portfolio_project_video_url
        CHECK (video_url IS NULL OR video_url ~* '^https?://\S+$'),
    CONSTRAINT chk_portfolio_project_repo_url
        CHECK (repo_url IS NULL OR repo_url ~* '^https?://\S+$')
);

CREATE TABLE IF NOT EXISTS portfolio.project_image (
    image_id   BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    project_id BIGINT NOT NULL,
    image_url  TEXT   NOT NULL,
    caption    TEXT   NULL,

    CONSTRAINT fk_portfolio_project_image_project
        FOREIGN KEY (project_id)
        REFERENCES portfolio.project (project_id)
        ON DELETE CASCADE,
    CONSTRAINT uq_portfolio_project_image_url UNIQUE (project_id, image_url),
    CONSTRAINT chk_portfolio_project_image_url
        CHECK (image_url ~* '^https?://\S+$')
);