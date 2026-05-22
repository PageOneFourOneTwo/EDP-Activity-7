-- ============================================================
--  Library Management System 2 — Extended Schema
--  Original: library_system2.sql (MariaDB 10.4 / phpMyAdmin)
--  Extended: Added users, user_roles, security_questions tables
--            for Authentication, Password Recovery, User Management
-- ============================================================

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";
SET NAMES utf8mb4;

-- ============================================================
--  DATABASE
-- ============================================================
CREATE DATABASE IF NOT EXISTS `library_system2`
  CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
USE `library_system2`;

-- ============================================================
--  TABLE: user_roles
-- ============================================================
CREATE TABLE `user_roles` (
  `role_id`   INT(11)      NOT NULL AUTO_INCREMENT,
  `role_name` VARCHAR(50)  NOT NULL,          -- Admin, Librarian, Member
  PRIMARY KEY (`role_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `user_roles` (`role_name`) VALUES
  ('Admin'),
  ('Librarian'),
  ('Member');

-- ============================================================
--  TABLE: security_questions
-- ============================================================
CREATE TABLE `security_questions` (
  `question_id` INT(11)      NOT NULL AUTO_INCREMENT,
  `question`    VARCHAR(200) NOT NULL,
  PRIMARY KEY (`question_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `security_questions` (`question`) VALUES
  ('What was the name of your first pet?'),
  ('What city were you born in?'),
  ('What is your mother''s maiden name?'),
  ('What was the name of your elementary school?'),
  ('What is your favorite book?');

-- ============================================================
--  TABLE: users   (accounts for system login)
-- ============================================================
CREATE TABLE `users` (
  `user_id`          INT(11)      NOT NULL AUTO_INCREMENT,
  `employee_id`      VARCHAR(20)  NOT NULL UNIQUE,   -- e.g. LIB-0001
  `username`         VARCHAR(50)  NOT NULL UNIQUE,
  `password_hash`    VARCHAR(255) NOT NULL,           -- SHA2-256 hex
  `first_name`       VARCHAR(50)  NOT NULL,
  `last_name`        VARCHAR(50)  NOT NULL,
  `email`            VARCHAR(100) NOT NULL UNIQUE,
  `role_id`          INT(11)      NOT NULL DEFAULT 2, -- default: Librarian
  `member_id`        INT(11)      DEFAULT NULL,       -- linked member (if role=Member)
  `question_id`      INT(11)      DEFAULT NULL,       -- security question FK
  `security_answer`  VARCHAR(255) DEFAULT NULL,       -- SHA2-256 of answer
  `reset_token`      VARCHAR(64)  DEFAULT NULL,       -- OTP / reset token
  `token_expiry`     DATETIME     DEFAULT NULL,
  `is_active`        TINYINT(1)   NOT NULL DEFAULT 1, -- 1=Active, 0=Inactive
  `created_at`       DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at`       DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`user_id`),
  KEY `role_id`     (`role_id`),
  KEY `member_id`   (`member_id`),
  KEY `question_id` (`question_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Seed accounts  (password = SHA2('admin123',256) for all demo accounts)
INSERT INTO `users`
  (`employee_id`,`username`,`password_hash`,`first_name`,`last_name`,`email`,`role_id`,`question_id`,`security_answer`,`is_active`)
VALUES
  ('ADM-0001','admin',    SHA2('admin123',256),    'System','Admin',     'admin@library.edu',     1, 1, SHA2('Fluffy',256), 1),
  ('LIB-0001','librarian',SHA2('admin123',256),    'Ana',   'Reyes',     'ana@library.edu',       2, 2, SHA2('Manila',256), 1),
  ('LIB-0002','bmorales', SHA2('lib2pass',256),    'Ben',   'Morales',   'ben@library.edu',       2, 3, SHA2('Santos',256), 1),
  ('MEM-0101','jdelacruz',SHA2('member123',256),   'Juan',  'Dela Cruz', 'juan@email.com',        3, 1, SHA2('Rex',256),    1);

-- ============================================================
--  TABLE: authors  (unchanged)
-- ============================================================
CREATE TABLE `authors` (
  `author_id`   INT(11)      NOT NULL AUTO_INCREMENT,
  `author_name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`author_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `authors` VALUES
(1,'J.K. Rowling'),(2,'George Orwell'),(3,'Jane Austen'),
(4,'Mark Twain'),(5,'Ernest Hemingway'),(6,'Agatha Christie'),
(7,'Stephen King'),(8,'Leo Tolstoy'),(9,'F. Scott Fitzgerald'),
(10,'Charles Dickens');

-- ============================================================
--  TABLE: books  (unchanged)
-- ============================================================
CREATE TABLE `books` (
  `book_id`   INT(11)      NOT NULL AUTO_INCREMENT,
  `title`     VARCHAR(150) NOT NULL,
  `author_id` INT(11)      DEFAULT NULL,
  `genre`     VARCHAR(50)  DEFAULT NULL,
  PRIMARY KEY (`book_id`),
  KEY `author_id` (`author_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `books` VALUES
(1,'Harry Potter',1,'Fantasy'),(2,'1984',2,'Dystopian'),
(3,'Pride and Prejudice',3,'Romance'),(4,'Adventures of Tom Sawyer',4,'Adventure'),
(5,'The Old Man and the Sea',5,'Fiction'),(6,'Murder on the Orient Express',6,'Mystery'),
(7,'The Shining',7,'Horror'),(8,'War and Peace',8,'Historical'),
(9,'The Great Gatsby',9,'Classic'),(10,'Oliver Twist',10,'Classic');

-- ============================================================
--  TABLE: book_copies  (unchanged)
-- ============================================================
CREATE TABLE `book_copies` (
  `copy_id`     INT(11) NOT NULL AUTO_INCREMENT,
  `book_id`     INT(11) DEFAULT NULL,
  `copy_number` INT(11) DEFAULT NULL,
  `status_`     ENUM('Available','Borrowed') DEFAULT 'Available',
  PRIMARY KEY (`copy_id`),
  KEY `book_id` (`book_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `book_copies` VALUES
(1,1,1,'Available'),(2,2,1,'Available'),(3,3,1,'Borrowed'),
(4,4,1,'Available'),(5,5,1,'Borrowed'),(6,6,1,'Available'),
(7,7,1,'Available'),(8,8,1,'Borrowed'),(9,9,1,'Available'),
(10,10,1,'Available');

-- ============================================================
--  TABLE: members  (unchanged)
-- ============================================================
CREATE TABLE `members` (
  `member_id`       INT(11)      NOT NULL AUTO_INCREMENT,
  `first_name`      VARCHAR(50)  DEFAULT NULL,
  `last_name`       VARCHAR(50)  DEFAULT NULL,
  `email`           VARCHAR(100) DEFAULT NULL,
  `membership_date` DATE         DEFAULT NULL,
  PRIMARY KEY (`member_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `members` VALUES
(1,'Juan','Dela Cruz','juan@email.com','2024-01-10'),
(2,'Maria','Santos','maria@email.com','2024-02-15'),
(3,'Pedro','Reyes','pedro@email.com','2024-03-01'),
(4,'Ana','Lopez','ana@email.com','2024-03-20'),
(5,'Mark','Garcia','mark@email.com','2024-04-05'),
(6,'Liza','Torres','liza@email.com','2024-04-18'),
(7,'Paul','Gomez','paul@email.com','2024-05-02'),
(8,'Jane','Flores','jane@email.com','2024-05-19'),
(9,'Carl','Rivera','carl@email.com','2024-06-01'),
(10,'Nina','Castro','nina@email.com','2024-06-10');

-- ============================================================
--  TABLE: loans  (unchanged structure, updated triggers)
-- ============================================================
CREATE TABLE `loans` (
  `loan_id`     INT(11) NOT NULL AUTO_INCREMENT,
  `member_id`   INT(11) DEFAULT NULL,
  `copy_id`     INT(11) DEFAULT NULL,
  `loan_date`   DATE    DEFAULT NULL,
  `return_date` DATE    DEFAULT NULL,
  PRIMARY KEY (`loan_id`),
  KEY `member_id` (`member_id`),
  KEY `copy_id`   (`copy_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO `loans` VALUES
(1,1,3,'2024-06-01','2024-06-10'),(2,2,5,'2024-06-02','2024-06-12'),
(3,3,8,'2024-06-03','2024-06-15'),(4,4,1,'2024-06-04','2024-06-14'),
(5,5,2,'2024-06-05','2024-06-18'),(6,6,4,'2024-06-06','2024-06-16'),
(7,7,6,'2024-06-07','2024-06-20'),(8,8,7,'2024-06-08','2024-06-21'),
(9,9,9,'2024-06-09','2024-06-22'),(10,10,10,'2024-06-10','2024-06-25'),
(11,1,1,'2026-03-11','2026-03-15');

-- ============================================================
--  TRIGGERS on loans
-- ============================================================
DELIMITER $$
CREATE TRIGGER `trg_after_loan_delete` AFTER DELETE ON `loans`
FOR EACH ROW UPDATE book_copies SET status_='Available' WHERE copy_id=OLD.copy_id$$

CREATE TRIGGER `trg_after_loan_insert` AFTER INSERT ON `loans`
FOR EACH ROW UPDATE book_copies SET status_='Borrowed' WHERE copy_id=NEW.copy_id$$

CREATE TRIGGER `trg_after_loan_update` AFTER UPDATE ON `loans`
FOR EACH ROW
  IF NEW.return_date IS NOT NULL THEN
    UPDATE book_copies SET status_='Available' WHERE copy_id=NEW.copy_id;
  END IF$$
DELIMITER ;

-- ============================================================
--  FOREIGN KEY CONSTRAINTS
-- ============================================================
ALTER TABLE `books`
  ADD CONSTRAINT `books_ibfk_1` FOREIGN KEY (`author_id`) REFERENCES `authors` (`author_id`);

ALTER TABLE `book_copies`
  ADD CONSTRAINT `book_copies_ibfk_1` FOREIGN KEY (`book_id`) REFERENCES `books` (`book_id`);

ALTER TABLE `loans`
  ADD CONSTRAINT `loans_ibfk_1` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`),
  ADD CONSTRAINT `loans_ibfk_2` FOREIGN KEY (`copy_id`)   REFERENCES `book_copies` (`copy_id`);

ALTER TABLE `users`
  ADD CONSTRAINT `users_ibfk_role`     FOREIGN KEY (`role_id`)     REFERENCES `user_roles` (`role_id`),
  ADD CONSTRAINT `users_ibfk_member`   FOREIGN KEY (`member_id`)   REFERENCES `members` (`member_id`),
  ADD CONSTRAINT `users_ibfk_question` FOREIGN KEY (`question_id`) REFERENCES `security_questions` (`question_id`);

-- ============================================================
--  VIEWS
-- ============================================================
CREATE VIEW `view_available_books` AS
  SELECT bc.copy_id, b.title, a.author_name, bc.copy_number, bc.status_ AS `status`
  FROM book_copies bc
  JOIN books   b ON bc.book_id   = b.book_id
  JOIN authors a ON b.author_id  = a.author_id
  WHERE bc.status_ = 'Available';

CREATE VIEW `view_borrowed_books` AS
  SELECT l.loan_id, m.first_name, m.last_name, b.title AS book_title,
         a.author_name, l.loan_date, l.return_date
  FROM loans l
  JOIN members    m  ON l.member_id = m.member_id
  JOIN book_copies bc ON l.copy_id  = bc.copy_id
  JOIN books       b  ON bc.book_id = b.book_id
  JOIN authors     a  ON b.author_id= a.author_id;

CREATE VIEW `view_member_loan_history` AS
  SELECT m.member_id, m.first_name, m.last_name,
         COUNT(l.loan_id) AS total_books_borrowed
  FROM members m
  LEFT JOIN loans l ON m.member_id = l.member_id
  GROUP BY m.member_id, m.first_name, m.last_name;

-- New view: user account list with role name
CREATE VIEW `view_user_accounts` AS
  SELECT u.user_id, u.employee_id, u.username, u.first_name, u.last_name,
         u.email, r.role_name, u.is_active, u.created_at, u.updated_at
  FROM users u
  JOIN user_roles r ON u.role_id = r.role_id;

-- ============================================================
--  STORED PROCEDURES
-- ============================================================
DELIMITER $$

CREATE PROCEDURE `GetMemberLoans` (IN p_member_id INT)
BEGIN
  SELECT l.loan_id, m.first_name, m.last_name, b.title AS book_title,
         a.author_name, l.loan_date, l.return_date
  FROM loans l
  JOIN members     m  ON l.member_id = m.member_id
  JOIN book_copies bc ON l.copy_id   = bc.copy_id
  JOIN books       b  ON bc.book_id  = b.book_id
  JOIN authors     a  ON b.author_id = a.author_id
  WHERE l.member_id = p_member_id;
END$$

CREATE PROCEDURE `AuthenticateUser` (IN p_employee_id VARCHAR(20), IN p_password_hash VARCHAR(255))
BEGIN
  SELECT u.user_id, u.employee_id, u.username, u.first_name, u.last_name,
         u.email, r.role_name, u.is_active
  FROM users u
  JOIN user_roles r ON u.role_id = r.role_id
  WHERE u.employee_id   = p_employee_id
    AND u.password_hash = p_password_hash
    AND u.is_active     = 1
  LIMIT 1;
END$$

CREATE PROCEDURE `SetResetToken` (IN p_employee_id VARCHAR(20), IN p_token VARCHAR(64), IN p_expiry DATETIME)
BEGIN
  UPDATE users SET reset_token=p_token, token_expiry=p_expiry
  WHERE employee_id=p_employee_id;
  SELECT ROW_COUNT() AS affected;
END$$

CREATE PROCEDURE `ValidateResetToken` (IN p_employee_id VARCHAR(20), IN p_token VARCHAR(64))
BEGIN
  SELECT user_id FROM users
  WHERE employee_id=p_employee_id AND reset_token=p_token AND token_expiry >= NOW()
  LIMIT 1;
END$$

CREATE PROCEDURE `ResetPassword` (IN p_employee_id VARCHAR(20), IN p_new_hash VARCHAR(255))
BEGIN
  UPDATE users SET password_hash=p_new_hash, reset_token=NULL, token_expiry=NULL
  WHERE employee_id=p_employee_id;
  SELECT ROW_COUNT() AS affected;
END$$

DELIMITER ;

-- ============================================================
--  FUNCTIONS
-- ============================================================
DELIMITER $$
CREATE FUNCTION `GetTotalLoansByMember` (p_member_id INT) RETURNS INT(11) DETERMINISTIC
BEGIN
  DECLARE total_loans INT;
  SELECT COUNT(*) INTO total_loans FROM loans WHERE member_id=p_member_id;
  RETURN total_loans;
END$$
DELIMITER ;

COMMIT;
